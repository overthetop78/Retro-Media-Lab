using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;
using K = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {

        private J.Value PcRelativeBasis => _b.Choose(Equal(Load(N.Word.Branch), N.ImmediateBranch),
            Sub(Load(N.Word.PendingCounter), U(sizeof(ushort))), Pc);

        private J.Value ReadBus(J.Value address, int bytes, bool signed = false)
        {
            J.Value value = ReadNativeBus(address, bytes);
            if (!signed || bytes == sizeof(uint)) return value;
            uint shift = (uint)((sizeof(uint) - bytes) * 8);
            return Binary(J.IrOp.ShiftArithmetic, Shl(value, shift), U(shift));
        }
        private void WriteBus(J.Value address, J.Value value, int bytes)
        {
            if (bytes == sizeof(byte)) value = And(value, byte.MaxValue);
            else if (bytes == sizeof(ushort)) value = And(value, ushort.MaxValue);
            Call(bytes switch
            {
                sizeof(byte) => N.Helper.Write8,
                sizeof(ushort) => N.Helper.Write16,
                sizeof(uint) => N.Helper.Write32,
                _ => throw new ArgumentOutOfRangeException(nameof(bytes))
            }, address, value);
        }
        private static int MoveBytes(K kind) => kind switch
        {
            K.Movbs or K.Movbm or K.Movbs0 or K.Movbs4 or K.Movbsg
                or K.Movbl or K.Movbp or K.Movbl0 or K.Movbl4 or K.Movblg => sizeof(byte),
            K.Movws or K.Movwm or K.Movws0 or K.Movws4 or K.Movwsg
                or K.Movwl or K.Movwp or K.Movwl0 or K.Movwl4 or K.Movwlg => sizeof(ushort),
            _ => sizeof(uint)
        };
        private bool TryEmitTransfers()
        {
            switch (_kind)
            {
                case K.Mov: Register(Rn, Register(Rm)); break;
                case K.Movi: Register(Rn, U(unchecked((uint)(sbyte)_opcode))); break;
                case K.Movt: Register(Rn, T); break;
                case K.Mova:
                    Register(0, Add(And(PcRelativeBasis, ~(uint)(sizeof(uint) - 1)), U((uint)(byte)_opcode * sizeof(uint))));
                    break;
                case K.Movwi:
                    Register(Rn, ReadBus(Add(PcRelativeBasis, U((uint)(byte)_opcode * sizeof(ushort))), sizeof(ushort), signed: true));
                    break;
                case K.Movli:
                    Register(Rn, ReadBus(Add(And(PcRelativeBasis, ~(uint)(sizeof(uint) - 1)),
                        U((uint)(byte)_opcode * sizeof(uint))), sizeof(uint)));
                    break;
                case K.Movbs: case K.Movws: case K.Movls:
                    WriteBus(Register(Rn), Register(Rm), MoveBytes(_kind));
                    break;
                case K.Movbm: case K.Movwm: case K.Movlm:
                {
                    uint bytes = (uint)MoveBytes(_kind);
                    J.Value value = Register(Rm);
                    Register(Rn, Sub(Register(Rn), U(bytes)));
                    WriteBus(Register(Rn), value, (int)bytes);
                    break;
                }
                case K.Movbs0: case K.Movws0: case K.Movls0:
                    WriteBus(Add(Register(Rn), Register(0)), Register(Rm), MoveBytes(_kind));
                    break;
                case K.Movbs4: case K.Movws4:
                    WriteBus(Add(Register(Rm), U((uint)(_opcode & 15) * (uint)MoveBytes(_kind))), Register(0), MoveBytes(_kind));
                    break;
                case K.Movls4:
                    WriteBus(Add(Register(Rn), U((uint)(_opcode & 15) * sizeof(uint))), Register(Rm), sizeof(uint));
                    break;
                case K.Movbsg: case K.Movwsg: case K.Movlsg:
                    WriteBus(Add(Load(N.Word.GlobalBase), U((uint)(byte)_opcode * (uint)MoveBytes(_kind))), Register(0), MoveBytes(_kind));
                    break;
                case K.Movbl: case K.Movwl:
                    Register(Rn, ReadBus(Register(Rm), MoveBytes(_kind), signed: true));
                    break;
                case K.Movll:
                    Register(Rn, ReadBus(Register(Rm), sizeof(uint)));
                    break;
                case K.Movbp: case K.Movwp: case K.Movlp:
                {
                    uint bytes = (uint)MoveBytes(_kind);
                    Register(Rn, ReadBus(Register(Rm), (int)bytes, signed: true));
                    if (Rn != Rm) Register(Rm, Add(Register(Rm), U(bytes)));
                    break;
                }
                case K.Movbl0: case K.Movwl0: case K.Movll0:
                    Register(Rn, ReadBus(Add(Register(Rm), Register(0)), MoveBytes(_kind), signed: true));
                    break;
                case K.Movbl4: case K.Movwl4:
                    Register(0, ReadBus(Add(Register(Rm), U((uint)(_opcode & 15) * (uint)MoveBytes(_kind))), MoveBytes(_kind), signed: true));
                    break;
                case K.Movll4:
                    Register(Rn, ReadBus(Add(Register(Rm), U((uint)(_opcode & 15) * sizeof(uint))), sizeof(uint)));
                    break;
                case K.Movblg: case K.Movwlg: case K.Movllg:
                    Register(0, ReadBus(Add(Load(N.Word.GlobalBase), U((uint)(byte)_opcode * (uint)MoveBytes(_kind))), MoveBytes(_kind), signed: true));
                    break;
                default:
                    return TryEmitMemoryLogical();
            }
            Complete();
            return true;
        }
        private bool TryEmitMemoryLogical()
        {
            switch (_kind)
            {
                case K.Tstm: case K.Andm: case K.Orm: case K.Xorm:
                {
                    J.Value source = ReadBus(Add(Load(N.Word.GlobalBase), Register(0)), sizeof(byte));
                    J.Value immediate = U((byte)_opcode);
                    if (_kind == K.Tstm) SetT(Equal(Binary(J.IrOp.And, source, immediate), 0));
                    else
                    {
                        J.Value result = Binary(_kind == K.Andm ? J.IrOp.And : _kind == K.Orm ? J.IrOp.Or : J.IrOp.Xor, source, immediate);
                        // The address is reread after the first callback.
                        WriteBus(Add(Load(N.Word.GlobalBase), Register(0)), result, sizeof(byte));
                    }
                    Complete();
                    return true;
                }
                case K.Tas:
                {
                    J.Value source = ReadBus(Register(Rn), sizeof(byte));
                    SetT(Equal(source, 0));
                    WriteBus(Register(Rn), Or(source, U(1u << 7)), sizeof(byte));
                    Complete();
                    return true;
                }
                default: return false;
            }
        }

        private enum ControlRegister { Status, GlobalBase, VectorBase, MultiplyHigh, MultiplyLow, Procedure }
        private J.Value ReadControl(ControlRegister field) => field switch
        {
            ControlRegister.Status => Load(N.Word.Status),
            ControlRegister.GlobalBase => Load(N.Word.GlobalBase),
            ControlRegister.VectorBase => Load(N.Word.VectorBase),
            ControlRegister.Procedure => Load(N.Word.Procedure),
            ControlRegister.MultiplyHigh => AccumulatorHigh,
            ControlRegister.MultiplyLow => AccumulatorLow,
            _ => throw new InvalidOperationException(N.StateError)
        };
        private void WriteControl(ControlRegister field, J.Value value)
        {
            switch (field)
            {
                case ControlRegister.Status: Store(N.Word.Status, And(value, N.StatusMask)); break;
                case ControlRegister.GlobalBase: Store(N.Word.GlobalBase, value); break;
                case ControlRegister.VectorBase: Store(N.Word.VectorBase, value); break;
                case ControlRegister.Procedure: Store(N.Word.Procedure, value); break;
                case ControlRegister.MultiplyHigh: StoreAccumulatorParts(value, AccumulatorLow); break;
                case ControlRegister.MultiplyLow: StoreAccumulatorParts(AccumulatorHigh, value); break;
                default: throw new InvalidOperationException(N.StateError);
            }
        }
        private bool TryEmitControlTransfers()
        {
            ControlRegister field;
            switch (_kind)
            {
                case K.Ldcsr: case K.Ldcmsr: case K.Stcsr: case K.Stcmsr: field = ControlRegister.Status; break;
                case K.Ldcgbr: case K.Ldcmgbr: case K.Stcgbr: case K.Stcmgbr: field = ControlRegister.GlobalBase; break;
                case K.Ldcvbr: case K.Ldcmvbr: case K.Stcvbr: case K.Stcmvbr: field = ControlRegister.VectorBase; break;
                case K.Ldsmach: case K.Ldsmmach: case K.Stsmach: case K.Stsmmach: field = ControlRegister.MultiplyHigh; break;
                case K.Ldsmacl: case K.Ldsmmacl: case K.Stsmacl: case K.Stsmmacl: field = ControlRegister.MultiplyLow; break;
                case K.Ldspr: case K.Ldsmpr: case K.Stspr: case K.Stsmpr: field = ControlRegister.Procedure; break;
                default: return false;
            }
            bool load = _kind is K.Ldcsr or K.Ldcmsr or K.Ldcgbr or K.Ldcmgbr or K.Ldcvbr or K.Ldcmvbr
                or K.Ldsmach or K.Ldsmmach or K.Ldsmacl or K.Ldsmmacl or K.Ldspr or K.Ldsmpr;
            bool memory = _kind is K.Ldcmsr or K.Ldcmgbr or K.Ldcmvbr or K.Ldsmmach or K.Ldsmmacl or K.Ldsmpr
                or K.Stcmsr or K.Stcmgbr or K.Stcmvbr or K.Stsmmach or K.Stsmmacl or K.Stsmpr;
            if (load)
            {
                WriteControl(field, memory ? ReadBus(Register(Rn), sizeof(uint)) : Register(Rn));
                if (memory) Register(Rn, Add(Register(Rn), U(sizeof(uint))));
            }
            else if (memory)
            {
                Register(Rn, Sub(Register(Rn), U(sizeof(uint))));
                WriteBus(Register(Rn), ReadControl(field), sizeof(uint));
            }
            else Register(Rn, ReadControl(field));
            Store(N.Word.InterruptDelay, U(1));
            Complete();
            return true;
        }
    }
}
