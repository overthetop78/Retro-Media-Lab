using RetroMediaLab.Chips.Common.Dynarec;
using R = RetroMediaLab.Chips.Common.Dynarec.X64.Register;
using W = RetroMediaLab.Chips.Common.Dynarec.X64.Width;
using A = RetroMediaLab.Chips.Common.Dynarec.X64.Arithmetic;
using C = RetroMediaLab.Chips.Common.Dynarec.X64.Condition;
using S = RetroMediaLab.Chips.Common.Dynarec.X64.Shift;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;
public sealed partial class Scu
{
    private static class DspX64Compiler
    {
        internal static byte[] Compile(DspNativeTranslation translation, Native.Abi abi)
        {
            var code = new X64.Emitter();
            var labels = new Dictionary<int, int>();
            var patches = new List<(int Patch, int Label)>();
            var cached = new Dictionary<int, R>();
            var constants = new Dictionary<int, long>();
            var aliases = new Dictionary<int, int>();
            R[] available = [R.R8, R.R9, R.R11];
            int position = 0;
            code.Move((R)abi.IntegerArgument(0).Register, R.R10, W.Qword);
            var instructionLabels = translation.Operations.Select((op, index) => (op, index)).Where(item => item.op.Op == DspNativeOp.Label).ToDictionary(item => item.op.Destination, item => item.index);
            var pendingValues = new Stack<int>();
            var visitedValues = new int[translation.Operations.Length];
            int visitGeneration = 0;
            bool NeedsValue(int slot)
            {
                var pending = pendingValues;
                pending.Clear();
                int stamp = ++visitGeneration;
                pending.Push(position + 1);
                var current = translation.Operations[position];
                if (current.Op is DspNativeOp.Jump or DspNativeOp.JumpZero or DspNativeOp.JumpNonzero)
                    pending.Push(instructionLabels[current.Destination]);
                while (pending.TryPop(out int index))
                {
                    while (index < translation.Operations.Length && visitedValues[index] != stamp)
                    {
                        visitedValues[index] = stamp;
                        var next = translation.Operations[index];
                        if (next.Op is DspNativeOp.Label)
                        {
                            index++;
                            continue;
                        }

                        if (next.Op is DspNativeOp.Jump)
                        {
                            pending.Push(instructionLabels[next.Destination]);
                            break;
                        }

                        bool unary = next.Op is DspNativeOp.Copy or DspNativeOp.Left or DspNativeOp.Right or DspNativeOp.JumpZero or DspNativeOp.JumpNonzero;
                        if (next.Op != DspNativeOp.Constant && (next.Left == slot || !unary && next.Right == slot || next.Op == DspNativeOp.WriteWord && next.Destination == slot))
                            return true;
                        if (next.Op is DspNativeOp.JumpZero or DspNativeOp.JumpNonzero)
                            pending.Push(instructionLabels[next.Destination]);
                        else if (next.Op != DspNativeOp.WriteWord && next.Destination == slot)
                            break;
                        index++;
                    }
                }

                return false;
            }

            void Flush()
            {
                foreach (var pair in cached)
                    if (NeedsValue(pair.Key))
                        code.Store(pair.Value, R.R10, pair.Key * sizeof(long), W.Qword);
                foreach (var pair in constants)
                    if (NeedsValue(pair.Key))
                    {
                        if (pair.Value is >= int.MinValue and <= int.MaxValue)
                            code.StoreImmediate((int)pair.Value, R.R10, pair.Key * sizeof(long), W.Qword);
                        else
                        {
                            code.MoveImmediate(pair.Value, R.Rcx, W.Qword);
                            code.Store(R.Rcx, R.R10, pair.Key * sizeof(long), W.Qword);
                        }
                    }

                foreach (var pair in aliases)
                    if (NeedsValue(pair.Key))
                    {
                        code.Load(R.R10, pair.Value * sizeof(long), R.Rcx, W.Qword);
                        code.Store(R.Rcx, R.R10, pair.Key * sizeof(long), W.Qword);
                    }

                cached.Clear();
                constants.Clear();
                aliases.Clear();
            }

            void Load(int slot, R register)
            {
                if (constants.TryGetValue(slot, out long value))
                    code.MoveImmediate(value, register, W.Qword);
                else if (cached.TryGetValue(slot, out R source))
                    code.Move(source, register, W.Qword);
                else
                    code.Load(R.R10, (aliases.TryGetValue(slot, out int sourceSlot) ? sourceSlot : slot) * sizeof(long), register, W.Qword);
            }

            int NextUse(int slot)
            {
                for (int i = position + 1; i < translation.Operations.Length; i++)
                {
                    var next = translation.Operations[i];
                    if (next.Op is DspNativeOp.Label or DspNativeOp.Jump or DspNativeOp.JumpZero or DspNativeOp.JumpNonzero)
                        return i;
                    if (next.Op != DspNativeOp.Constant && (next.Left == slot || next.Right == slot || next.Op == DspNativeOp.WriteWord && next.Destination == slot))
                        return i;
                    if (next.Op != DspNativeOp.WriteWord && next.Destination == slot)
                        return int.MaxValue;
                }

                return int.MaxValue;
            }

            void Store(int slot)
            {
                cached.Remove(slot);
                constants.Remove(slot);
                aliases.Remove(slot);
                if (slot < (int)DspSlot.Count)
                {
                    foreach (int alias in aliases.Where(pair => pair.Value == slot).Select(pair => pair.Key).ToArray())
                    {
                        if (NeedsValue(alias))
                        {
                            code.Load(R.R10, slot * sizeof(long), R.Rcx, W.Qword);
                            code.Store(R.Rcx, R.R10, alias * sizeof(long), W.Qword);
                        }

                        aliases.Remove(alias);
                    }

                    code.Store(R.Rax, R.R10, slot * sizeof(long), W.Qword);
                    return;
                }

                if (!NeedsValue(slot))
                    return;
                R register = available[0];
                bool found = false;
                foreach (R candidate in available)
                    if (!cached.ContainsValue(candidate))
                    {
                        register = candidate;
                        found = true;
                        break;
                    }

                if (!found)
                {
                    var victim = cached.MaxBy(pair => NextUse(pair.Key));
                    register = victim.Value;
                    if (NeedsValue(victim.Key))
                        code.Store(register, R.R10, victim.Key * sizeof(long), W.Qword);
                    cached.Remove(victim.Key);
                }

                code.Move(R.Rax, register, W.Qword);
                cached[slot] = register;
            }

            void Branch(int label, C? condition = null) => patches.Add((code.ReserveJump(condition), label));
            for (position = 0; position < translation.Operations.Length; position++)
            {
                var op = translation.Operations[position];
                if (op.Op == DspNativeOp.Label)
                {
                    Flush();
                    labels.Add(op.Destination, code.Position);
                    continue;
                }

                if (op.Op == DspNativeOp.Jump)
                {
                    Flush();
                    Branch(op.Destination);
                    continue;
                }

                if (op.Op == DspNativeOp.Constant)
                {
                    cached.Remove(op.Destination);
                    aliases.Remove(op.Destination);
                    constants[op.Destination] = op.Value;
                    continue;
                }

                if (op.Op == DspNativeOp.Copy && op.Destination >= (int)DspSlot.Count && op.Left < (int)DspSlot.Count)
                {
                    cached.Remove(op.Destination);
                    constants.Remove(op.Destination);
                    aliases[op.Destination] = op.Left;
                    continue;
                }

                Load(op.Left, R.Rax);
                switch (op.Op)
                {
                    case DspNativeOp.Copy:
                        break;
                    case DspNativeOp.Left:
                        code.Shift(S.Left, (byte)op.Value, R.Rax, W.Qword);
                        break;
                    case DspNativeOp.Right:
                        code.Shift(S.Right, (byte)op.Value, R.Rax, W.Qword);
                        break;
                    case DspNativeOp.JumpZero:
                    case DspNativeOp.JumpNonzero:
                        Flush();
                        code.Test(R.Rax, R.Rax, W.Qword);
                        Branch(op.Destination, op.Op == DspNativeOp.JumpZero ? C.Zero : C.NotZero);
                        continue;
                    default:
                        Load(op.Right, R.Rdx);
                        switch (op.Op)
                        {
                            case DspNativeOp.Add:
                                code.Binary(A.Add, R.Rdx, R.Rax, W.Qword);
                                break;
                            case DspNativeOp.Subtract:
                                code.Binary(A.Subtract, R.Rdx, R.Rax, W.Qword);
                                break;
                            case DspNativeOp.And:
                                code.Binary(A.And, R.Rdx, R.Rax, W.Qword);
                                break;
                            case DspNativeOp.Or:
                                code.Binary(A.Or, R.Rdx, R.Rax, W.Qword);
                                break;
                            case DspNativeOp.Xor:
                                code.Binary(A.Xor, R.Rdx, R.Rax, W.Qword);
                                break;
                            case DspNativeOp.Multiply:
                                code.MultiplySigned(R.Rdx, R.Rax, W.Qword);
                                break;
                            case DspNativeOp.Equal:
                            case DspNativeOp.Less:
                                code.Binary(A.Compare, R.Rdx, R.Rax, W.Qword);
                                code.SetCondition(op.Op == DspNativeOp.Equal ? C.Zero : C.Carry, R.Rax);
                                code.MoveExtend(R.Rax, R.Rax, W.Byte, W.Qword, false);
                                break;
                            case DspNativeOp.ReadWord:
                                code.LoadIndexed(R.Rax, R.Rdx, 2, 0, R.Rax, W.Dword);
                                break;
                            case DspNativeOp.WriteWord:
                                Load(op.Destination, R.Rcx);
                                code.StoreIndexed(R.Rcx, R.Rax, R.Rdx, 2, 0, W.Dword);
                                continue;
                        }

                        break;
                }

                Store(op.Destination);
            }

            position = translation.Operations.Length - 1;
            Flush();
            foreach (var patch in patches)
                code.PatchJump(patch.Patch, labels[patch.Label]);
            Load((int)DspSlot.Used, R.Rax);
            code.Return();
            return code.ToArray();
        }
    }
}
