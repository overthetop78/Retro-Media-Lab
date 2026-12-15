using RetroMediaLab.Chips.Common.Dynarec;
using R = RetroMediaLab.Chips.Common.Dynarec.Arm64.Register;
using C = RetroMediaLab.Chips.Common.Dynarec.Arm64.Condition;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private static class DspArm64Compiler
    {
        internal static byte[] Compile(DspNativeTranslation translation, Native.Abi abi)
        {
            var code = new Arm64.Emitter();
            var labels = new Dictionary<int, Arm64.Emitter.Label>();
            Arm64.Emitter.Label Label(int id)
            {
                if (!labels.TryGetValue(id, out var label))
                    labels.Add(id, label = code.CreateLabel());
                return label;
            }

            code.Move((R)abi.IntegerArgument(0).Register, R.X9);
            void Load(int slot,R register)
            {
                if(!IsDspHardwareSlot(slot)) { code.Load(R.X9,DspWorkOffset(slot),register); return; }
                var field=DspNativeHardwareFields[slot];
                code.Load(R.X9,DspWorkOffset((int)DspSlot.Hardware),R.X13);
                code.Load(R.X13,field.Offset,register,field.Size);
                if(field.Signed) { code.ShiftLeft(register, DspSign32ExtensionShift, register); code.ShiftRight(register, DspSign32ExtensionShift, register, arithmetic: true); }
            }
            void Store(int slot,R register=R.X10)
            {
                if(!IsDspHardwareSlot(slot)) { code.Store(register,R.X9,DspWorkOffset(slot)); return; }
                var field=DspNativeHardwareFields[slot]; code.Load(R.X9,DspWorkOffset((int)DspSlot.Hardware),R.X13);
                code.Store(register,R.X13,field.Offset,field.Size);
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
                    code.MoveImmediate(unchecked((ulong)op.Value), R.X10);
                else
                {
                    Load(op.Left, R.X10);
                    switch (op.Op)
                    {
                        case DspNativeOp.Copy:
                            break;
                        case DspNativeOp.SignExtend32:
                            code.ShiftLeft(R.X10, DspSign32ExtensionShift, R.X10);
                            code.ShiftRight(R.X10, DspSign32ExtensionShift, R.X10, arithmetic: true);
                            break;
                        case DspNativeOp.ExtractBit:
                            code.ShiftRight(R.X10, (int)op.Value, R.X10);
                            code.MoveImmediate(1, R.X11);
                            code.And(R.X10, R.X11, R.X10);
                            break;
                        case DspNativeOp.RotateLeft32:
                            code.Move(R.X10, R.X11);
                            code.ShiftLeft(R.X10, (int)op.Value, R.X10);
                            code.ShiftRight(R.X11, DspSign32ExtensionShift - (int)op.Value, R.X11);
                            code.Or(R.X10, R.X11, R.X10);
                            code.ShiftLeft(R.X10, DspSign32ExtensionShift, R.X10);
                            code.ShiftRight(R.X10, DspSign32ExtensionShift, R.X10);
                            break;
                        case DspNativeOp.Left:
                            code.ShiftLeft(R.X10, (int)op.Value, R.X10);
                            break;
                        case DspNativeOp.Right:
                            code.ShiftRight(R.X10, (int)op.Value, R.X10);
                            break;
                        case DspNativeOp.JumpZero:
                        case DspNativeOp.JumpNonzero:
                            code.Compare(R.X10, R.Zero);
                            code.Jump(Label(op.Destination), op.Op == DspNativeOp.JumpZero ? C.Equal : C.NotEqual);
                            continue;
                        default:
                            Load(op.Right, R.X11);
                            switch (op.Op)
                            {
                                case DspNativeOp.ReplaceBits:
                                    code.MoveImmediate(unchecked((ulong)~op.Value), R.X12);
                                    code.And(R.X10, R.X12, R.X10);
                                    code.Or(R.X10, R.X11, R.X10);
                                    break;
                                case DspNativeOp.Add:
                                    code.Add(R.X10, R.X11, R.X10);
                                    break;
                                case DspNativeOp.Subtract:
                                    code.Subtract(R.X10, R.X11, R.X10);
                                    break;
                                case DspNativeOp.And:
                                    code.And(R.X10, R.X11, R.X10);
                                    break;
                                case DspNativeOp.Or:
                                    code.Or(R.X10, R.X11, R.X10);
                                    break;
                                case DspNativeOp.Xor:
                                    code.Xor(R.X10, R.X11, R.X10);
                                    break;
                                case DspNativeOp.Multiply:
                                    code.Multiply(R.X10, R.X11, R.X10);
                                    break;
                                case DspNativeOp.Equal:
                                case DspNativeOp.Less:
                                    var yes = code.CreateLabel();
                                    var done = code.CreateLabel();
                                    code.Compare(R.X10, R.X11);
                                    code.Jump(yes, op.Op == DspNativeOp.Equal ? C.Equal : C.NoCarry);
                                    code.MoveImmediate(0, R.X10);
                                    code.Jump(done);
                                    code.Mark(yes);
                                    code.MoveImmediate(1, R.X10);
                                    code.Mark(done);
                                    break;
                                case DspNativeOp.ReadWord:
                                    code.ShiftLeft(R.X11, 2, R.X11);
                                    code.Add(R.X10, R.X11, R.X10);
                                    code.Load(R.X10, 0, R.X10, 4);
                                    break;
                                case DspNativeOp.WriteWord:
                                    code.ShiftLeft(R.X11, 2, R.X11);
                                    code.Add(R.X10, R.X11, R.X10);
                                    Load(op.Destination, R.X12);
                                    code.Store(R.X12, R.X10, 0, 4);
                                    continue;
                            }

                            break;
                    }
                }

                Store(op.Destination);
            }

            Load((int)DspSlot.Used, R.X0);
            code.Return();
            return code.ToArray();
        }
    }
}
