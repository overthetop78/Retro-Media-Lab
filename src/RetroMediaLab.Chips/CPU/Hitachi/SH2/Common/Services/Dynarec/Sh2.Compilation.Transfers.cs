using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {

        private Dynarec.Value PcRelativeBasis => _index != 0 ? Pc : Choose(Equal(Load(Sh2CompilationConstants.Word.Branch), Sh2CompilationConstants.ImmediateBranch),
            Sub(Load(Sh2CompilationConstants.Word.PendingCounter), U(sizeof(ushort))), Pc);

        private Dynarec.Value ReadBus(Dynarec.Value address, int bytes, bool signed = false)
        {
            Dynarec.Value value = ReadNativeBus(address, bytes);
            if (!signed || bytes == sizeof(uint)) return value;
            uint shift = (uint)((sizeof(uint) - bytes) * 8);
            return Binary(Dynarec.IrOp.ShiftArithmetic, Shl(value, shift), U(shift));
        }
        private void WriteBus(Dynarec.Value address, Dynarec.Value value, int bytes)
        {
            if (bytes == sizeof(byte)) value = And(value, byte.MaxValue);
            else if (bytes == sizeof(ushort)) value = And(value, ushort.MaxValue);
            if (!HasProfile(Sh2CompilationConstants.WordWriteProfile))
            {
                WriteUncached(address, value, bytes);
                return;
            }

            var miss = bytes switch
            {
                sizeof(byte) => Sh2CompilationConstants.Helper.WordWriteMiss8,
                sizeof(ushort) => Sh2CompilationConstants.Helper.WordWriteMiss16,
                sizeof(uint) => Sh2CompilationConstants.Helper.WordWriteMiss32,
                _ => throw new ArgumentOutOfRangeException(nameof(bytes))
            };
            int mapped = _b.CreateBlock(), bus = _b.CreateBlock(), done = _b.CreateBlock();
            _b.Branch(WideLess(LoadWide(Sh2CompilationConstants.Word.Cycles),
                LoadWide(Sh2CompilationConstants.Word.BusDeadline)), mapped, bus);
            _b.SelectBlock(mapped);
            var offset = bytes == sizeof(byte) && BitConverter.IsLittleEndian ? Xor(address, U(1)) : address;
            var word = bytes == sizeof(uint) && BitConverter.IsLittleEndian
                ? Or(Shl(value, Sh2CompilationConstants.OpcodeBits), Shr(value, Sh2CompilationConstants.OpcodeBits))
                : value;
            var access = RequiredViewAccess(Sh2CompilationConstants.Space.Words, bytes, false) with { WriteService = (int)miss };
            WriteMemory(UnsignedAddress(offset), word, access);
            _b.Jump(done);
            _b.SelectBlock(bus);
            WriteUncached(address, value, bytes);
            _b.Jump(done);
            _b.SelectBlock(done);
        }

        private void WriteUncached(Dynarec.Value address, Dynarec.Value value, int bytes)
        {
            Call(bytes switch
            {
                sizeof(byte) => Sh2CompilationConstants.Helper.Write8,
                sizeof(ushort) => Sh2CompilationConstants.Helper.Write16,
                sizeof(uint) => Sh2CompilationConstants.Helper.Write32,
                _ => throw new ArgumentOutOfRangeException(nameof(bytes))
            }, address, value);
        }
        private static int MoveBytes(InstructionKind kind) => kind switch
        {
            InstructionKind.Movbs or InstructionKind.Movbm or InstructionKind.Movbs0 or InstructionKind.Movbs4 or InstructionKind.Movbsg
                or InstructionKind.Movbl or InstructionKind.Movbp or InstructionKind.Movbl0 or InstructionKind.Movbl4 or InstructionKind.Movblg => sizeof(byte),
            InstructionKind.Movws or InstructionKind.Movwm or InstructionKind.Movws0 or InstructionKind.Movws4 or InstructionKind.Movwsg
                or InstructionKind.Movwl or InstructionKind.Movwp or InstructionKind.Movwl0 or InstructionKind.Movwl4 or InstructionKind.Movwlg => sizeof(ushort),
            _ => sizeof(uint)
        };
        private bool TryEmitTransfers()
        {
            switch (_kind)
            {
                case InstructionKind.Mov: Register(Rn, Register(Rm)); break;
                case InstructionKind.Movi: Register(Rn, U(unchecked((uint)(sbyte)_opcode))); break;
                case InstructionKind.Movt: Register(Rn, T); break;
                case InstructionKind.Mova:
                    Register(0, Add(And(PcRelativeBasis, ~(uint)(sizeof(uint) - 1)), U((uint)(byte)_opcode * sizeof(uint))));
                    break;
                case InstructionKind.Movwi:
                    Register(Rn, ReadBus(Add(PcRelativeBasis, U((uint)(byte)_opcode * sizeof(ushort))), sizeof(ushort), signed: true));
                    break;
                case InstructionKind.Movli:
                    Register(Rn, ReadBus(Add(And(PcRelativeBasis, ~(uint)(sizeof(uint) - 1)),
                        U((uint)(byte)_opcode * sizeof(uint))), sizeof(uint)));
                    break;
                case InstructionKind.Movbs: case InstructionKind.Movws: case InstructionKind.Movls:
                    WriteBus(Register(Rn), Register(Rm), MoveBytes(_kind));
                    break;
                case InstructionKind.Movbm: case InstructionKind.Movwm: case InstructionKind.Movlm:
                {
                    uint bytes = (uint)MoveBytes(_kind);
                    Dynarec.Value value = Register(Rm);
                    Register(Rn, Sub(Register(Rn), U(bytes)));
                    WriteBus(Register(Rn), value, (int)bytes);
                    break;
                }
                case InstructionKind.Movbs0: case InstructionKind.Movws0: case InstructionKind.Movls0:
                    WriteBus(Add(Register(Rn), Register(0)), Register(Rm), MoveBytes(_kind));
                    break;
                case InstructionKind.Movbs4: case InstructionKind.Movws4:
                    WriteBus(Add(Register(Rm), U((uint)(_opcode & 15) * (uint)MoveBytes(_kind))), Register(0), MoveBytes(_kind));
                    break;
                case InstructionKind.Movls4:
                    WriteBus(Add(Register(Rn), U((uint)(_opcode & 15) * sizeof(uint))), Register(Rm), sizeof(uint));
                    break;
                case InstructionKind.Movbsg: case InstructionKind.Movwsg: case InstructionKind.Movlsg:
                    WriteBus(Add(Load(Sh2CompilationConstants.Word.GlobalBase), U((uint)(byte)_opcode * (uint)MoveBytes(_kind))), Register(0), MoveBytes(_kind));
                    break;
                case InstructionKind.Movbl: case InstructionKind.Movwl:
                    Register(Rn, ReadBus(Register(Rm), MoveBytes(_kind), signed: true));
                    break;
                case InstructionKind.Movll:
                    Register(Rn, ReadBus(Register(Rm), sizeof(uint)));
                    break;
                case InstructionKind.Movbp: case InstructionKind.Movwp: case InstructionKind.Movlp:
                {
                    uint bytes = (uint)MoveBytes(_kind);
                    Register(Rn, ReadBus(Register(Rm), (int)bytes, signed: true));
                    if (Rn != Rm) Register(Rm, Add(Register(Rm), U(bytes)));
                    break;
                }
                case InstructionKind.Movbl0: case InstructionKind.Movwl0: case InstructionKind.Movll0:
                    Register(Rn, ReadBus(Add(Register(Rm), Register(0)), MoveBytes(_kind), signed: true));
                    break;
                case InstructionKind.Movbl4: case InstructionKind.Movwl4:
                    Register(0, ReadBus(Add(Register(Rm), U((uint)(_opcode & 15) * (uint)MoveBytes(_kind))), MoveBytes(_kind), signed: true));
                    break;
                case InstructionKind.Movll4:
                    Register(Rn, ReadBus(Add(Register(Rm), U((uint)(_opcode & 15) * sizeof(uint))), sizeof(uint)));
                    break;
                case InstructionKind.Movblg: case InstructionKind.Movwlg: case InstructionKind.Movllg:
                    Register(0, ReadBus(Add(Load(Sh2CompilationConstants.Word.GlobalBase), U((uint)(byte)_opcode * (uint)MoveBytes(_kind))), MoveBytes(_kind), signed: true));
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
                case InstructionKind.Tstm: case InstructionKind.Andm: case InstructionKind.Orm: case InstructionKind.Xorm:
                {
                    Dynarec.Value source = ReadBus(Add(Load(Sh2CompilationConstants.Word.GlobalBase), Register(0)), sizeof(byte));
                    Dynarec.Value immediate = U((byte)_opcode);
                    if (_kind == InstructionKind.Tstm) SetT(Equal(Binary(Dynarec.IrOp.And, source, immediate), 0));
                    else
                    {
                        Dynarec.Value result = Binary(_kind == InstructionKind.Andm ? Dynarec.IrOp.And : _kind == InstructionKind.Orm ? Dynarec.IrOp.Or : Dynarec.IrOp.Xor, source, immediate);
                        // The address is reread after the first callback.
                        WriteBus(Add(Load(Sh2CompilationConstants.Word.GlobalBase), Register(0)), result, sizeof(byte));
                    }
                    Complete();
                    return true;
                }
                case InstructionKind.Tas:
                {
                    Dynarec.Value source = ReadBus(Register(Rn), sizeof(byte));
                    SetT(Equal(source, 0));
                    WriteBus(Register(Rn), Or(source, U(1u << 7)), sizeof(byte));
                    Complete();
                    return true;
                }
                default: return false;
            }
        }

        private enum ControlRegister { Status, GlobalBase, VectorBase, MultiplyHigh, MultiplyLow, Procedure }
        private Dynarec.Value ReadControl(ControlRegister field) => field switch
        {
            ControlRegister.Status => Load(Sh2CompilationConstants.Word.Status),
            ControlRegister.GlobalBase => Load(Sh2CompilationConstants.Word.GlobalBase),
            ControlRegister.VectorBase => Load(Sh2CompilationConstants.Word.VectorBase),
            ControlRegister.Procedure => Load(Sh2CompilationConstants.Word.Procedure),
            ControlRegister.MultiplyHigh => AccumulatorHigh,
            ControlRegister.MultiplyLow => AccumulatorLow,
            _ => throw new InvalidOperationException(Sh2CompilationConstants.StateError)
        };
        private void WriteControl(ControlRegister field, Dynarec.Value value)
        {
            switch (field)
            {
                case ControlRegister.Status: Store(Sh2CompilationConstants.Word.Status, And(value, Sh2CompilationConstants.StatusMask)); break;
                case ControlRegister.GlobalBase: Store(Sh2CompilationConstants.Word.GlobalBase, value); break;
                case ControlRegister.VectorBase: Store(Sh2CompilationConstants.Word.VectorBase, value); break;
                case ControlRegister.Procedure: Store(Sh2CompilationConstants.Word.Procedure, value); break;
                case ControlRegister.MultiplyHigh: StoreAccumulatorParts(value, AccumulatorLow); break;
                case ControlRegister.MultiplyLow: StoreAccumulatorParts(AccumulatorHigh, value); break;
                default: throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            }
        }
        private bool TryEmitControlTransfers()
        {
            ControlRegister field;
            switch (_kind)
            {
                case InstructionKind.Ldcsr: case InstructionKind.Ldcmsr: case InstructionKind.Stcsr: case InstructionKind.Stcmsr: field = ControlRegister.Status; break;
                case InstructionKind.Ldcgbr: case InstructionKind.Ldcmgbr: case InstructionKind.Stcgbr: case InstructionKind.Stcmgbr: field = ControlRegister.GlobalBase; break;
                case InstructionKind.Ldcvbr: case InstructionKind.Ldcmvbr: case InstructionKind.Stcvbr: case InstructionKind.Stcmvbr: field = ControlRegister.VectorBase; break;
                case InstructionKind.Ldsmach: case InstructionKind.Ldsmmach: case InstructionKind.Stsmach: case InstructionKind.Stsmmach: field = ControlRegister.MultiplyHigh; break;
                case InstructionKind.Ldsmacl: case InstructionKind.Ldsmmacl: case InstructionKind.Stsmacl: case InstructionKind.Stsmmacl: field = ControlRegister.MultiplyLow; break;
                case InstructionKind.Ldspr: case InstructionKind.Ldsmpr: case InstructionKind.Stspr: case InstructionKind.Stsmpr: field = ControlRegister.Procedure; break;
                default: return false;
            }
            bool load = _kind is InstructionKind.Ldcsr or InstructionKind.Ldcmsr or InstructionKind.Ldcgbr or InstructionKind.Ldcmgbr or InstructionKind.Ldcvbr or InstructionKind.Ldcmvbr
                or InstructionKind.Ldsmach or InstructionKind.Ldsmmach or InstructionKind.Ldsmacl or InstructionKind.Ldsmmacl or InstructionKind.Ldspr or InstructionKind.Ldsmpr;
            bool memory = _kind is InstructionKind.Ldcmsr or InstructionKind.Ldcmgbr or InstructionKind.Ldcmvbr or InstructionKind.Ldsmmach or InstructionKind.Ldsmmacl or InstructionKind.Ldsmpr
                or InstructionKind.Stcmsr or InstructionKind.Stcmgbr or InstructionKind.Stcmvbr or InstructionKind.Stsmmach or InstructionKind.Stsmmacl or InstructionKind.Stsmpr;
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
            if (_index + 1 == _length)
                Store(Sh2CompilationConstants.Word.InterruptDelay, U(1));
            Complete();
            return true;
        }
    }
}
