using RetroMediaLab.Chips.Common.Dynarec;
using R = RetroMediaLab.Chips.Common.Dynarec.X86.Register;
using A = RetroMediaLab.Chips.Common.Dynarec.X86.Arithmetic;
using C = RetroMediaLab.Chips.Common.Dynarec.X86.Condition;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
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
            void Load(int slot,R low=R.Eax,R high=R.Edx)
            {
                if(!IsDspHardwareSlot(slot)) { code.Load(R.Esi,DspWorkOffset(slot),low); code.Load(R.Esi,DspWorkOffset(slot)+sizeof(int),high); return; }
                var field=DspNativeHardwareFields[slot];
                code.Load(R.Esi,DspWorkOffset((int)DspSlot.Hardware),R.Edi);
                if(field.Size>=sizeof(int)) code.Load(R.Edi,field.Offset,low);
                else
                {
                    code.Load(R.Edi,field.Offset & ~(sizeof(int) - 1),low);
                    if((field.Offset & (sizeof(int) - 1))!=0) code.ShiftRight(low,(byte)((field.Offset & (sizeof(int) - 1)) * DspBitsPerByte));
                    code.BinaryImmediate(A.And,field.Size == sizeof(byte) ? byte.MaxValue : ushort.MaxValue,low);
                }
                if(field.Size==sizeof(long)) code.Load(R.Edi,field.Offset+sizeof(int),high);
                else if(field.Signed) { code.Move(low,high); code.ShiftRight(high, DspRotateBitShift, true); }
                else code.MoveImmediate(0,high);
            }
            void Store(int slot)
            {
                if(!IsDspHardwareSlot(slot)) { code.Store(R.Eax,R.Esi,DspWorkOffset(slot)); code.Store(R.Edx,R.Esi,DspWorkOffset(slot)+sizeof(int)); return; }
                var field=DspNativeHardwareFields[slot]; code.Load(R.Esi,DspWorkOffset((int)DspSlot.Hardware),R.Edi);
                if(field.Size>=sizeof(int))
                {
                    code.Store(R.Eax,R.Edi,field.Offset); if(field.Size==sizeof(long)) code.Store(R.Edx,R.Edi,field.Offset+sizeof(int));
                }
                else
                {
                    int bits=(field.Offset & (sizeof(int) - 1)) * DspBitsPerByte; int mask=field.Size == sizeof(byte) ? byte.MaxValue : ushort.MaxValue;
                    code.Load(R.Edi,field.Offset & ~(sizeof(int) - 1),R.Ecx); code.BinaryImmediate(A.And,~(mask<<bits),R.Ecx);
                    code.Move(R.Eax,R.Ebx); code.BinaryImmediate(A.And,mask,R.Ebx); if(bits!=0) code.ShiftLeft(R.Ebx,(byte)bits);
                    code.Binary(A.Or,R.Ebx,R.Ecx); code.Store(R.Ecx,R.Edi,field.Offset & ~(sizeof(int) - 1));
                }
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

            void Multiply(int right)
            {
                Load(right, R.Ecx, R.Ebx);
                code.MultiplySignedWide(R.Ecx);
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
                        case DspNativeOp.SignExtend32:
                            code.Move(R.Eax, R.Edx);
                            code.ShiftRight(R.Edx, DspRotateBitShift, arithmetic: true);
                            break;
                        case DspNativeOp.ExtractBit:
                            Shift(false, (int)op.Value);
                            code.BinaryImmediate(A.And, 1, R.Eax);
                            code.MoveImmediate(0, R.Edx);
                            break;
                        case DspNativeOp.RotateLeft32:
                            code.Move(R.Eax, R.Ecx);
                            code.ShiftLeft(R.Eax, (byte)op.Value);
                            code.ShiftRight(R.Ecx, (byte)(DspSign32ExtensionShift - op.Value));
                            code.Binary(A.Or, R.Ecx, R.Eax);
                            code.MoveImmediate(0, R.Edx);
                            break;
                        case DspNativeOp.Left:
                        case DspNativeOp.Right:
                            Shift(op.Op == DspNativeOp.Left, (int)op.Value);
                            break;
                        case DspNativeOp.Multiply:
                            Multiply(op.Right);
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
                                case DspNativeOp.ReplaceBits:
                                    code.BinaryImmediate(A.And, ~(int)op.Value, R.Eax);
                                    code.BinaryImmediate(A.And, (int)(~op.Value >> DspSign32ExtensionShift), R.Edx);
                                    code.Binary(A.Or, R.Ecx, R.Eax);
                                    code.Binary(A.Or, R.Ebx, R.Edx);
                                    break;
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
                                    code.Load(R.Esi, DspWorkOffset(op.Destination), R.Edx);
                                    code.Store(R.Edx, R.Eax, 0);
                                    continue;
                            }

                            break;
                    }
                }

                Store(op.Destination);
            }

            code.Load(R.Esi, DspWorkOffset((int)DspSlot.Used), R.Eax);
            code.Pop(R.Ebp);
            code.Pop(R.Edi);
            code.Pop(R.Ebx);
            code.Pop(R.Esi);
            code.Return();
            return code.ToArray();
        }
    }
}
