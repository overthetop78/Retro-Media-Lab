using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2JitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;
using InstructionKind = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2InstructionKind;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed partial class Sh2NativeInstructionEmitter
{
    private DynarecApi.Value CallValue(Sh2JitConstants.Helper helper, params DynarecApi.Value[] arguments)
        => _b.Call((int)helper, DynarecApi.IrType.I32, arguments);
    private void Call(Sh2JitConstants.Helper helper, params DynarecApi.Value[] arguments)
        => _b.Call((int)helper, null, arguments);
    private DynarecApi.Value ReadBus(DynarecApi.Value address, int bytes, bool signed = false)
    {
        DynarecApi.Value value = CallValue(bytes switch
        {
            sizeof(byte) => Sh2JitConstants.Helper.Read8,
            sizeof(ushort) => Sh2JitConstants.Helper.Read16,
            sizeof(uint) => Sh2JitConstants.Helper.Read32,
            _ => throw new ArgumentOutOfRangeException(nameof(bytes))
        }, address);
        if (!signed || bytes == sizeof(uint)) return value;
        uint shift = (uint)((sizeof(uint) - bytes) * 8);
        return Binary(DynarecApi.IrOp.ShiftArithmetic, Shl(value, shift), U(shift));
    }
    private void WriteBus(DynarecApi.Value address, DynarecApi.Value value, int bytes)
    {
        if (bytes == sizeof(byte)) value = And(value, byte.MaxValue);
        else if (bytes == sizeof(ushort)) value = And(value, ushort.MaxValue);
        Call(bytes switch
        {
            sizeof(byte) => Sh2JitConstants.Helper.Write8,
            sizeof(ushort) => Sh2JitConstants.Helper.Write16,
            sizeof(uint) => Sh2JitConstants.Helper.Write32,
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
                WriteBus(Add(Load(Sh2JitConstants.Word.GlobalBase), U((uint)(byte)_opcode * (uint)MoveBytes(_kind))), Register(0), MoveBytes(_kind));
                break;
            case InstructionKind.Movbl: case InstructionKind.Movwl:
                Register(Rn, ReadBus(Register(Rm), MoveBytes(_kind), signed: true));
                break;
            case InstructionKind.Movll:
            {
                DynarecApi.Value address = Register(Rm);
                _b.BeginIf(NonZero(CallValue(Sh2JitConstants.Helper.CheckWait, address, U(Sh2JitConstants.LongReadWaitSize))));
                Charge(1);
                Complete();
                _b.EndIf();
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
                Register(0, ReadBus(Add(Load(Sh2JitConstants.Word.GlobalBase), U((uint)(byte)_opcode * (uint)MoveBytes(_kind))), MoveBytes(_kind), signed: true));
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
                DynarecApi.Value source = ReadBus(Add(Load(Sh2JitConstants.Word.GlobalBase), Register(0)), sizeof(byte));
                DynarecApi.Value immediate = U((byte)_opcode);
                if (_kind == InstructionKind.Tstm) SetT(Equal(Binary(DynarecApi.IrOp.And, source, immediate), 0));
                else
                {
                    DynarecApi.Value result = Binary(_kind == InstructionKind.Andm ? DynarecApi.IrOp.And : _kind == InstructionKind.Orm ? DynarecApi.IrOp.Or : DynarecApi.IrOp.Xor, source, immediate);
                    // The address is reread after the first callback.
                    WriteBus(Add(Load(Sh2JitConstants.Word.GlobalBase), Register(0)), result, sizeof(byte));
                }
                Sequential(3);
                return true;
            }
            case InstructionKind.Tas:
            {
                DynarecApi.Value source = ReadBus(Register(Rn), sizeof(byte));
                SetT(Equal(source, 0));
                WriteBus(Register(Rn), Or(source, U(1u << 7)), sizeof(byte));
                Sequential(4);
                return true;
            }
            default: return false;
        }
    }
}
