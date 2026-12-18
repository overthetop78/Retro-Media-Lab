using RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Enums;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80BusJitConstants;
using F = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80Flags;
using A = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services.Z80BusIrArithmetic;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        private void EmitBase()
        {
            int opcode = _opcode;
            if ((opcode & 0xcf) == 0x03)
            { PairOperation(CpuZ80Operation.IncrementPair, 2); return; }
            if ((opcode & 0xcf) == 0x0b)
            { PairOperation(CpuZ80Operation.DecrementPair, 2); return; }
            if ((opcode & 0xcf) == 0x09)
            { PairOperation(CpuZ80Operation.AddPair, 7); return; }
            if ((opcode & 0xcf) == 0xc5)
            {
                int pair = (opcode >> 4) & 3;
                Push(CpuZ80Operation.PushPair, Pair(pair, stack: true));
                return;
            }
            if ((opcode & 0xc7) == 0xc4)
            { ImmediateWord(CpuZ80Operation.CallConditional); return; }
            if ((opcode & 0xc7) == 0xc0)
            { Internal(1, CpuZ80Flow.InternalConditionalReturn); return; }
            if ((opcode & 0xc7) == 0xc7)
            {
                Store(N.Word.Address, (uint)(opcode & 0x38));
                Store(N.Word.WZ, (uint)(opcode & 0x38));
                Push(CpuZ80Operation.Restart, Load(N.Word.PC));
                return;
            }
            if ((opcode & 0xc0) == 0x80)
            {
                int source = opcode & 7;
                if (source != 6) { Arithmetic(Register(source)); Retire(); }
                else if (_index != CpuZ80Index.None) Indexed(CpuZ80Operation.IndexedArithmetic);
                else Read(Load(N.Word.HL), CpuZ80Flow.ReadArithmetic);
                return;
            }
            if ((opcode & 0xc7) == 0xc6)
            {
                Store(N.Word.Operation, (uint)CpuZ80Operation.ArithmeticImmediate);
                Operand(CpuZ80Flow.ImmediateByte);
                return;
            }
            if ((opcode & 0xc6) == 0x04 && ((opcode >> 3) & 7) != 6)
            {
                int register = (opcode >> 3) & 7;
                A.Result result = A.IncrementDecrement8(_b, Register(register), Flags, (opcode & 1) != 0);
                SetRegister(register, result.Value);
                SetFlags(result.Flags);
                Retire();
                return;
            }
            if ((opcode & 0xc0) == 0x40)
            {
                if (opcode == 0x76)
                {
                    Control(N.ControlAction.Halted, true);
                    Retire();
                    return;
                }
                int destination = (opcode >> 3) & 7, source = opcode & 7;
                if (_index != CpuZ80Index.None && (destination == 6 || source == 6))
                {
                    Store(N.Word.RegisterCode, (uint)(destination == 6 ? source : destination));
                    Indexed(destination == 6 ? CpuZ80Operation.IndexedWriteRegister
                        : CpuZ80Operation.IndexedReadRegister);
                }
                else if (destination == 6) Write(Load(N.Word.HL), Register(source));
                else if (source == 6)
                {
                    Store(N.Word.RegisterCode, (uint)destination);
                    Read(Load(N.Word.HL), CpuZ80Flow.ReadRegister);
                }
                else { SetRegister(destination, Register(source)); Retire(); }
                return;
            }
            if ((opcode & 0xc7) == 0x06)
            {
                int register = (opcode >> 3) & 7;
                Store(N.Word.RegisterCode, (uint)register);
                if (register == 6 && _index != CpuZ80Index.None)
                    Indexed(CpuZ80Operation.IndexedImmediate);
                else
                {
                    Store(N.Word.Operation, (uint)CpuZ80Operation.LoadImmediateByte);
                    Operand(CpuZ80Flow.ImmediateByte);
                }
                return;
            }
            if ((opcode & 0xcf) == 0x01)
            {
                Store(N.Word.PairCode, (uint)((opcode >> 4) & 3));
                ImmediateWord(CpuZ80Operation.LoadImmediatePair);
                return;
            }
            if ((opcode & 0xcf) == 0xc1)
            {
                Store(N.Word.PairCode, (uint)((opcode >> 4) & 3));
                Pop(CpuZ80Operation.PopPair);
                return;
            }
            if ((opcode & 0xc7) == 0xc2)
            { ImmediateWord(CpuZ80Operation.JumpConditional); return; }
            switch (opcode)
            {
                case 0x00: Retire(); break;
                case 0x07: case 0x0f: case 0x17: case 0x1f:
                    Apply(A.Rotate(_b, Accumulator, Flags, (opcode >> 3) & 3, accumulator: true));
                    Retire();
                    break;
                case 0x2f:
                    SetAccumulator(Xor(Accumulator, C(N.ByteMask)));
                    SetFlags(Or(And(Flags, F.Sign | F.Zero | F.ParityOverflow | F.Carry),
                        Or(C(F.HalfCarry | F.Subtract), And(Accumulator, F.ResultBits))));
                    Retire();
                    break;
                case 0x27:
                    Apply(A.DecimalAdjust(_b, Accumulator, Flags));
                    Retire();
                    break;
                case 0x37: case 0x3f:
                    bool history = (Z80CarryFlagSource)(byte)(_key.Variant >> N.FieldBits)
                        == Z80CarryFlagSource.AccumulatorWithQHistory;
                    SetFlags(A.ComplementCarry(_b, Accumulator, Flags,
                        Load(N.Word.Q), opcode == 0x3f, history));
                    Retire();
                    break;
                case 0xf9: PairOperation(CpuZ80Operation.LoadStackPointer, 2); break;
                case 0xcd: ImmediateWord(CpuZ80Operation.Call); break;
                case 0x10:
                    Store(N.Word.Operation, (uint)CpuZ80Operation.DecrementJumpRelative);
                    Internal(1, CpuZ80Flow.InternalRelativeRead);
                    break;
                case 0x18:
                    Store(N.Word.Operation, (uint)CpuZ80Operation.JumpRelative);
                    Operand(CpuZ80Flow.ImmediateByte);
                    break;
                case 0x20: case 0x28: case 0x30: case 0x38:
                    Store(N.Word.Operation, (uint)CpuZ80Operation.JumpRelativeConditional);
                    Operand(CpuZ80Flow.ImmediateByte);
                    break;
                case 0x34: case 0x35:
                    CpuZ80Operation modify = opcode == 0x34
                        ? CpuZ80Operation.IncrementMemory : CpuZ80Operation.DecrementMemory;
                    Store(N.Word.Operation, (uint)modify);
                    if (_index != CpuZ80Index.None) Indexed(modify);
                    else
                    {
                        Store(N.Word.Address, Load(N.Word.HL));
                        Read(Load(N.Word.Address), CpuZ80Flow.ReadModifyWrite);
                    }
                    break;
                case 0x02: case 0x12:
                    J.Value storeAddress = Load(opcode == 0x02 ? N.Word.BC : N.Word.DE);
                    LatchByteStore(storeAddress);
                    Write(storeAddress, Accumulator);
                    break;
                case 0x0a: case 0x1a:
                    J.Value readAddress = Load(opcode == 0x0a ? N.Word.BC : N.Word.DE);
                    LatchNext(readAddress);
                    Store(N.Word.RegisterCode, 7);
                    Read(readAddress, CpuZ80Flow.ReadRegister);
                    break;
                case 0x08: Exchange(N.Word.AF, N.Word.AlternateAF); Retire(); break;
                case 0xd9:
                    Exchange(N.Word.BC, N.Word.AlternateBC);
                    Exchange(N.Word.DE, N.Word.AlternateDE);
                    Exchange(N.Word.HL, N.Word.AlternateHL);
                    Retire();
                    break;
                case 0xeb: Exchange(N.Word.DE, N.Word.HL); Retire(); break;
                case 0xe3:
                    Store(N.Word.TemporaryWord, ActivePair);
                    Read(Load(N.Word.SP), CpuZ80Flow.ExchangeLow);
                    break;
                case 0x32: ImmediateWord(CpuZ80Operation.WriteAbsoluteByte); break;
                case 0x3a: ImmediateWord(CpuZ80Operation.ReadAbsoluteByte); break;
                case 0x22: case 0x2a:
                    Store(N.Word.PairCode, 2);
                    ImmediateWord(opcode == 0x22 ? CpuZ80Operation.WriteAbsoluteWord
                        : CpuZ80Operation.ReadAbsoluteWord);
                    break;
                case 0xc3: ImmediateWord(CpuZ80Operation.JumpAbsolute); break;
                case 0xe9: Store(N.Word.PC, ActivePair); Retire(); break;
                case 0xc9: Pop(CpuZ80Operation.Return); break;
                case 0xd3: case 0xdb:
                    Store(N.Word.Operation, (uint)(opcode == 0xd3
                        ? CpuZ80Operation.OutputImmediate : CpuZ80Operation.InputImmediate));
                    Operand(CpuZ80Flow.ImmediateByte);
                    break;
                case 0xf3: Interrupt(N.InterruptAction.Disable); Retire(); break;
                case 0xfb: Interrupt(N.InterruptAction.Enable); Retire(); break;
                case 0xdd: case 0xfd:
                    Store(N.Word.Q, 0);
                    Store(N.Word.Index, (uint)(opcode == 0xdd ? CpuZ80Index.IX : CpuZ80Index.IY));
                    Fetch(index: true);
                    break;
                case 0xed:
                    Store(N.Word.Index, (uint)CpuZ80Index.None);
                    Fetch(ed: true);
                    break;
                case 0xcb:
                    if (_index != CpuZ80Index.None) Operand(CpuZ80Flow.IndexCbDisplacement);
                    else Fetch(cb: true);
                    break;
                default: Call(N.Helper.Unsupported, C(_opcode)); break;
            }
        }
    }
}
