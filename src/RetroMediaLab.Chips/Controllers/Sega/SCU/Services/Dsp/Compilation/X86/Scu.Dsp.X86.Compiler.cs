using RetroMediaLab.Chips.Common.Dynarec;
using R = RetroMediaLab.Chips.Common.Dynarec.X86.Register;
using A = RetroMediaLab.Chips.Common.Dynarec.X86.Arithmetic;
using C = RetroMediaLab.Chips.Common.Dynarec.X86.Condition;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;
public sealed partial class Scu
{
    private static class DspX86Compiler
    {
        internal static byte[] Compile(DspNativeTranslation translation, Native.Abi abi)
        {
            var code = new X86.Emitter();
            var labels = new Dictionary<int, X86.Emitter.Label>();
            X86.Emitter.Label Label(int id)
            {
                if (!labels.TryGetValue(id, out var label))
                    labels.Add(id, label = code.CreateLabel());
                return label;
            }

            code.Push(R.Esi);
            code.Push(R.Ebx);
            code.Push(R.Edi);
            code.Push(R.Ebp);
            code.Load(R.Esp, abi.IntegerArgument(0).StackOffset + 4 * sizeof(int), R.Esi);
            void Load(int slot, R low = R.Eax, R high = R.Edx)
            {
                code.Load(R.Esi, slot * sizeof(long), low);
                code.Load(R.Esi, slot * sizeof(long) + sizeof(int), high);
            }

            void Store(int slot)
            {
                code.Store(R.Eax, R.Esi, slot * sizeof(long));
                code.Store(R.Edx, R.Esi, slot * sizeof(long) + sizeof(int));
            }

            void Shift(bool left, int bits)
            {
                if (bits == 0)
                    return;
                if (bits >= 32)
                {
                    if (left)
                    {
                        code.Move(R.Eax, R.Edx);
                        code.MoveImmediate(0, R.Eax);
                        if (bits > 32)
                            code.ShiftLeft(R.Edx, (byte)(bits - 32));
                    }
                    else
                    {
                        code.Move(R.Edx, R.Eax);
                        code.MoveImmediate(0, R.Edx);
                        if (bits > 32)
                            code.ShiftRight(R.Eax, (byte)(bits - 32));
                    }
                }
                else if (left)
                {
                    code.Move(R.Eax, R.Ecx);
                    code.ShiftRight(R.Ecx, (byte)(32 - bits));
                    code.ShiftLeft(R.Edx, (byte)bits);
                    code.Binary(A.Or, R.Ecx, R.Edx);
                    code.ShiftLeft(R.Eax, (byte)bits);
                }
                else
                {
                    code.Move(R.Edx, R.Ecx);
                    code.ShiftLeft(R.Ecx, (byte)(32 - bits));
                    code.ShiftRight(R.Eax, (byte)bits);
                    code.Binary(A.Or, R.Ecx, R.Eax);
                    code.ShiftRight(R.Edx, (byte)bits);
                }
            }

            void Multiply(int left, int right)
            {
                code.MoveImmediate(0, R.Edi);
                code.MoveImmediate(0, R.Ebp);
                for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 4 - i; j++)
                    {
                        code.Load(R.Esi, left * 8 + i / 2 * 4, R.Eax);
                        if ((i & 1) != 0)
                            code.ShiftRight(R.Eax, 16);
                        code.BinaryImmediate(A.And, 0xffff, R.Eax);
                        code.Load(R.Esi, right * 8 + j / 2 * 4, R.Ecx);
                        if ((j & 1) != 0)
                            code.ShiftRight(R.Ecx, 16);
                        code.BinaryImmediate(A.And, 0xffff, R.Ecx);
                        code.MultiplySigned(R.Ecx, R.Eax);
                        code.MoveImmediate(0, R.Edx);
                        Shift(true, 16 * (i + j));
                        code.Binary(A.Add, R.Eax, R.Edi);
                        code.Binary(A.AddCarry, R.Edx, R.Ebp);
                    }

                code.Move(R.Edi, R.Eax);
                code.Move(R.Ebp, R.Edx);
            }

            foreach (var op in translation.Operations)
            {
                if (op.Op == DspNativeOp.Label)
                {
                    code.Mark(Label(op.Destination));
                    continue;
                }

                if (op.Op == DspNativeOp.Jump)
                {
                    code.Jump(Label(op.Destination));
                    continue;
                }

                if (op.Op == DspNativeOp.Constant)
                {
                    code.MoveImmediate(unchecked((uint)op.Value), R.Eax);
                    code.MoveImmediate(unchecked((uint)(op.Value >> 32)), R.Edx);
                }
                else
                {
                    Load(op.Left);
                    switch (op.Op)
                    {
                        case DspNativeOp.Copy:
                            break;
                        case DspNativeOp.Left:
                        case DspNativeOp.Right:
                            Shift(op.Op == DspNativeOp.Left, (int)op.Value);
                            break;
                        case DspNativeOp.Multiply:
                            Multiply(op.Left, op.Right);
                            break;
                        case DspNativeOp.JumpZero:
                        case DspNativeOp.JumpNonzero:
                            code.Binary(A.Or, R.Edx, R.Eax);
                            code.Jump(Label(op.Destination), op.Op == DspNativeOp.JumpZero ? C.Zero : C.NotZero);
                            continue;
                        default:
                            Load(op.Right, R.Ecx, R.Ebx);
                            switch (op.Op)
                            {
                                case DspNativeOp.Add:
                                    code.Binary(A.Add, R.Ecx, R.Eax);
                                    code.Binary(A.AddCarry, R.Ebx, R.Edx);
                                    break;
                                case DspNativeOp.Subtract:
                                    code.Binary(A.Subtract, R.Ecx, R.Eax);
                                    code.Binary(A.SubtractBorrow, R.Ebx, R.Edx);
                                    break;
                                case DspNativeOp.And:
                                case DspNativeOp.Or:
                                case DspNativeOp.Xor:
                                    A arithmetic = op.Op == DspNativeOp.And ? A.And : op.Op == DspNativeOp.Or ? A.Or : A.Xor;
                                    code.Binary(arithmetic, R.Ecx, R.Eax);
                                    code.Binary(arithmetic, R.Ebx, R.Edx);
                                    break;
                                case DspNativeOp.Equal:
                                case DspNativeOp.Less:
                                    var yes = code.CreateLabel();
                                    var no = code.CreateLabel();
                                    var done = code.CreateLabel();
                                    code.Binary(A.Compare, R.Ebx, R.Edx);
                                    if (op.Op == DspNativeOp.Less)
                                    {
                                        code.Jump(yes, C.Carry);
                                        code.Jump(no, C.NotZero);
                                    }
                                    else
                                        code.Jump(no, C.NotZero);
                                    code.Binary(A.Compare, R.Ecx, R.Eax);
                                    code.Jump(yes, op.Op == DspNativeOp.Equal ? C.Zero : C.Carry);
                                    code.Mark(no);
                                    code.MoveImmediate(0, R.Eax);
                                    code.Jump(done);
                                    code.Mark(yes);
                                    code.MoveImmediate(1, R.Eax);
                                    code.Mark(done);
                                    code.MoveImmediate(0, R.Edx);
                                    break;
                                case DspNativeOp.ReadWord:
                                    code.LoadIndexed(R.Eax, R.Ecx, 4, 0, R.Eax);
                                    code.MoveImmediate(0, R.Edx);
                                    break;
                                case DspNativeOp.WriteWord:
                                    code.ShiftLeft(R.Ecx, 2);
                                    code.Binary(A.Add, R.Ecx, R.Eax);
                                    code.Load(R.Esi, op.Destination * sizeof(long), R.Edx);
                                    code.Store(R.Edx, R.Eax, 0);
                                    continue;
                            }

                            break;
                    }
                }

                Store(op.Destination);
            }

            code.Load(R.Esi, (int)DspSlot.Used * sizeof(long), R.Eax);
            code.Pop(R.Ebp);
            code.Pop(R.Edi);
            code.Pop(R.Ebx);
            code.Pop(R.Esi);
            code.Return();
            return code.ToArray();
        }
    }
}
