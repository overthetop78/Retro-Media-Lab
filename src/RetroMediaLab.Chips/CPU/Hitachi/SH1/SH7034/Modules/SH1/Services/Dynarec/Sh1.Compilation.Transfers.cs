using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh1CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1.Sh1CompilationConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Enums.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1;

internal sealed partial class Sh1NativeInstructionEmitter
{
    private Dynarec.Value CallValue(Sh1CompilationConstants.Helper helper, params Dynarec.Value[] arguments)
        => CallService(helper, Dynarec.DataType.I32, arguments);
    private void Call(Sh1CompilationConstants.Helper helper, params Dynarec.Value[] arguments)
        => CallService(helper, null, arguments);
    private Dynarec.Value CallService(Sh1CompilationConstants.Helper helper,
        Dynarec.DataType? result, ReadOnlySpan<Dynarec.Value> arguments)
    {
        int before = _b.AddExit(_key, [], false);
        Dynarec.Value value = _b.Call((int)helper, arguments, result, before, out int site);
        _b.SetCallSuccessExit(site, _b.AddExit(_key, [], true));
        return value;
    }
    private Dynarec.Value ReadBus(Dynarec.Value address, int bytes, bool signed = false)
    {
        Dynarec.Value value = CallValue(bytes switch
        {
            sizeof(byte) => Sh1CompilationConstants.Helper.Read8,
            sizeof(ushort) => Sh1CompilationConstants.Helper.Read16,
            sizeof(uint) => Sh1CompilationConstants.Helper.Read32,
            _ => throw new ArgumentOutOfRangeException(nameof(bytes))
        }, address);
        if (!signed || bytes == sizeof(uint)) return value;
        uint shift = (uint)((sizeof(uint) - bytes) * 8);
        return Binary(Dynarec.IrOp.ShiftArithmetic, Shl(value, shift), U(shift));
    }
    private void WriteBus(Dynarec.Value address, Dynarec.Value value, int bytes)
    {
        if (bytes == sizeof(byte)) value = And(value, byte.MaxValue);
        else if (bytes == sizeof(ushort)) value = And(value, ushort.MaxValue);
        Call(bytes switch
        {
            sizeof(byte) => Sh1CompilationConstants.Helper.Write8,
            sizeof(ushort) => Sh1CompilationConstants.Helper.Write16,
            sizeof(uint) => Sh1CompilationConstants.Helper.Write32,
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
                Register(0, Add(And(Add(Pc, U(sizeof(uint))), ~(uint)(sizeof(uint) - 1)), U((uint)(byte)_opcode * sizeof(uint))));
                break;
            case InstructionKind.Movwi:
                Register(Rn, ReadBus(Add(Pc, U((uint)(byte)_opcode * sizeof(ushort) + sizeof(uint))), sizeof(ushort), signed: true));
                break;
            case InstructionKind.Movli:
                Register(Rn, ReadBus(Add(And(Add(Pc, U(sizeof(uint))), ~(uint)(sizeof(uint) - 1)),
                    U((uint)(byte)_opcode * sizeof(uint))), sizeof(uint)));
                break;
            case InstructionKind.Movbs: case InstructionKind.Movws: case InstructionKind.Movls:
                WriteBus(Register(Rn), Register(Rm), MoveBytes(_kind));
                break;
            case InstructionKind.Movbm: case InstructionKind.Movwm: case InstructionKind.Movlm:
            {
                uint bytes = (uint)MoveBytes(_kind);
                WriteBus(Sub(Register(Rn), U(bytes)), Register(Rm), (int)bytes);
                // The original predecrement store publishes Rn after the bus
                // callback, using the then-current register value.
                Register(Rn, Sub(Register(Rn), U(bytes)));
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
                WriteBus(Add(Load(Sh1CompilationConstants.Word.GlobalBase), U((uint)(byte)_opcode * (uint)MoveBytes(_kind))), Register(0), MoveBytes(_kind));
                break;
            case InstructionKind.Movbl: case InstructionKind.Movwl:
                Register(Rn, ReadBus(Register(Rm), MoveBytes(_kind), signed: true));
                break;
            case InstructionKind.Movll:
            {
                Dynarec.Value address = Register(Rm);
                BeginIf(NonZero(CallValue(Sh1CompilationConstants.Helper.CheckWait, address, U(Sh1CompilationConstants.LongReadWaitSize))));
                Charge(1);
                Complete();
                EndIf();
                Register(Rn, ReadBus(address, sizeof(uint)));
                break;
            }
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
                Register(0, ReadBus(Add(Load(Sh1CompilationConstants.Word.GlobalBase), U((uint)(byte)_opcode * (uint)MoveBytes(_kind))), MoveBytes(_kind), signed: true));
                break;
            default:
                return TryEmitMemoryLogical();
        }
        Sequential();
        return true;
    }
    private bool TryEmitMemoryLogical()
    {
        switch (_kind)
        {
            case InstructionKind.Tstm: case InstructionKind.Andm: case InstructionKind.Orm: case InstructionKind.Xorm:
            {
                Dynarec.Value source = ReadBus(Add(Load(Sh1CompilationConstants.Word.GlobalBase), Register(0)), sizeof(byte));
                Dynarec.Value immediate = U((byte)_opcode);
                if (_kind == InstructionKind.Tstm) SetT(Equal(Binary(Dynarec.IrOp.And, source, immediate), 0));
                else
                {
                    Dynarec.Value result = Binary(_kind == InstructionKind.Andm ? Dynarec.IrOp.And : _kind == InstructionKind.Orm ? Dynarec.IrOp.Or : Dynarec.IrOp.Xor, source, immediate);
                    // The address is reread after the first callback.
                    WriteBus(Add(Load(Sh1CompilationConstants.Word.GlobalBase), Register(0)), result, sizeof(byte));
                }
                Sequential(3);
                return true;
            }
            case InstructionKind.Tas:
            {
                Dynarec.Value source = ReadBus(Register(Rn), sizeof(byte));
                SetT(Equal(source, 0));
                WriteBus(Register(Rn), Or(source, U(1u << 7)), sizeof(byte));
                Sequential(4);
                return true;
            }
            default: return false;
        }
    }
}
