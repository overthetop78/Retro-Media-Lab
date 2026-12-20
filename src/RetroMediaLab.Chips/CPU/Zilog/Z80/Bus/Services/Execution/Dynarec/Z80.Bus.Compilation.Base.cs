using Z80DecodeTable = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Z80DecodeTable;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;
using Z80CompilationArithmetic = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationArithmetic;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Enums;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80BusCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusCompilationConstants;
using Z80Flags = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80Flags;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        private void EmitBase()
        {
            int opcode = _opcode;
            ref readonly var decoded = ref Z80DecodeTable.Decode(_opcode);
            if (decoded.Family == Z80InstructionFamily.IncrementPair)
            { PairOperation(CpuZ80Operation.IncrementPair, 2); return; }
            if (decoded.Family == Z80InstructionFamily.DecrementPair)
            { PairOperation(CpuZ80Operation.DecrementPair, 2); return; }
            if (decoded.Family == Z80InstructionFamily.AddPair)
            { PairOperation(CpuZ80Operation.AddPair, 7); return; }
            if (decoded.Family == Z80InstructionFamily.PushPair)
            {
                int pair = decoded.Pair;
                Push(CpuZ80Operation.PushPair, Pair(pair, stack: true));
                return;
            }
            if (decoded.Family == Z80InstructionFamily.CallConditional)
            { ImmediateWord(CpuZ80Operation.CallConditional); return; }
            if (decoded.Family == Z80InstructionFamily.ReturnConditional)
            { Internal(1, CpuZ80Flow.InternalConditionalReturn); return; }
            if (decoded.Family == Z80InstructionFamily.Restart)
            {
                Store(Z80BusCompilationConstants.Word.Address, (uint)(decoded.RestartVector));
                Store(Z80BusCompilationConstants.Word.WZ, (uint)(decoded.RestartVector));
                Push(CpuZ80Operation.Restart, Load(Z80BusCompilationConstants.Word.PC));
                return;
            }
            if (decoded.Family == Z80InstructionFamily.ArithmeticRegister)
            {
                int source = decoded.Source;
                if (source != 6) { Arithmetic(Register(source)); Retire(); }
                else if (_index != CpuZ80Index.None) Indexed(CpuZ80Operation.IndexedArithmetic);
                else Read(Load(Z80BusCompilationConstants.Word.HL), CpuZ80Flow.ReadArithmetic);
                return;
            }
            if (decoded.Family == Z80InstructionFamily.ArithmeticImmediate)
            {
                Store(Z80BusCompilationConstants.Word.Operation, (uint)CpuZ80Operation.ArithmeticImmediate);
                Operand(CpuZ80Flow.ImmediateByte);
                return;
            }
            if (decoded.Family == Z80InstructionFamily.IncrementDecrementByte && (decoded.Register) != 6)
            {
                int register = decoded.Register;
                Z80CompilationArithmetic.Result result = Z80CompilationArithmetic.IncrementDecrement8(_b, FlagsAccess, Register(register), Flags, (opcode & 1) != 0);
                SetRegister(register, result.Value);
                SetFlags(result.Flags);
                Retire();
                return;
            }
            if (decoded.Family == Z80InstructionFamily.LoadRegister)
            {
                if (opcode == 0x76)
                {
                    Control(Z80BusCompilationConstants.ControlAction.Halted, true);
                    Retire();
                    return;
                }
                int destination = decoded.Register, source = decoded.Source;
                if (_index != CpuZ80Index.None && (destination == 6 || source == 6))
                {
                    Store(Z80BusCompilationConstants.Word.RegisterCode, (uint)(destination == 6 ? source : destination));
                    Indexed(destination == 6 ? CpuZ80Operation.IndexedWriteRegister
                        : CpuZ80Operation.IndexedReadRegister);
                }
                else if (destination == 6) Write(Load(Z80BusCompilationConstants.Word.HL), Register(source));
                else if (source == 6)
                {
                    Store(Z80BusCompilationConstants.Word.RegisterCode, (uint)destination);
                    Read(Load(Z80BusCompilationConstants.Word.HL), CpuZ80Flow.ReadRegister);
                }
                else { SetRegister(destination, Register(source)); Retire(); }
                return;
            }
            if (decoded.Family == Z80InstructionFamily.LoadByteImmediate)
            {
                int register = decoded.Register;
                Store(Z80BusCompilationConstants.Word.RegisterCode, (uint)register);
                if (register == 6 && _index != CpuZ80Index.None)
                    Indexed(CpuZ80Operation.IndexedImmediate);
                else
                {
                    Store(Z80BusCompilationConstants.Word.Operation, (uint)CpuZ80Operation.LoadImmediateByte);
                    Operand(CpuZ80Flow.ImmediateByte);
                }
                return;
            }
            if (decoded.Family == Z80InstructionFamily.LoadPairImmediate)
            {
                Store(Z80BusCompilationConstants.Word.PairCode, (uint)(decoded.Pair));
                ImmediateWord(CpuZ80Operation.LoadImmediatePair);
                return;
            }
            if (decoded.Family == Z80InstructionFamily.PopPair)
            {
                Store(Z80BusCompilationConstants.Word.PairCode, (uint)(decoded.Pair));
                Pop(CpuZ80Operation.PopPair);
                return;
            }
            if (decoded.Family == Z80InstructionFamily.JumpConditional)
            { ImmediateWord(CpuZ80Operation.JumpConditional); return; }
            switch (opcode)
            {
                case 0x00: Retire(); break;
                case 0x07: case 0x0f: case 0x17: case 0x1f:
                    Apply(Z80CompilationArithmetic.RotateOperand(_b, FlagsAccess, Accumulator, Flags, (opcode >> 3) & 3, accumulator: true));
                    Retire();
                    break;
                case 0x2f:
                    SetAccumulator(Xor(Accumulator, C(Z80BusCompilationConstants.ByteMask)));
                    SetFlags(Or(And(Flags, Z80Flags.Sign | Z80Flags.Zero | Z80Flags.ParityOverflow | Z80Flags.Carry),
                        Or(C(Z80Flags.HalfCarry | Z80Flags.Subtract), And(Accumulator, Z80Flags.ResultBits))));
                    Retire();
                    break;
                case 0x27:
                    Apply(Z80CompilationArithmetic.DecimalAdjust(_b, FlagsAccess, Accumulator, Flags));
                    Retire();
                    break;
                case 0x37: case 0x3f:
                    bool history = (Z80CarryFlagSource)(byte)(_key.Variant >> Z80BusCompilationConstants.FieldBits)
                        == Z80CarryFlagSource.AccumulatorWithQHistory;
                    SetFlags(Z80CompilationArithmetic.ComplementCarry(_b, Accumulator, Flags,
                        Load(Z80BusCompilationConstants.Word.Q), opcode == 0x3f, history));
                    Retire();
                    break;
                case 0xf9: PairOperation(CpuZ80Operation.LoadStackPointer, 2); break;
                case 0xcd: ImmediateWord(CpuZ80Operation.Call); break;
                case 0x10:
                    Store(Z80BusCompilationConstants.Word.Operation, (uint)CpuZ80Operation.DecrementJumpRelative);
                    Internal(1, CpuZ80Flow.InternalRelativeRead);
                    break;
                case 0x18:
                    Store(Z80BusCompilationConstants.Word.Operation, (uint)CpuZ80Operation.JumpRelative);
                    Operand(CpuZ80Flow.ImmediateByte);
                    break;
                case 0x20: case 0x28: case 0x30: case 0x38:
                    Store(Z80BusCompilationConstants.Word.Operation, (uint)CpuZ80Operation.JumpRelativeConditional);
                    Operand(CpuZ80Flow.ImmediateByte);
                    break;
                case 0x34: case 0x35:
                    CpuZ80Operation modify = opcode == 0x34
                        ? CpuZ80Operation.IncrementMemory : CpuZ80Operation.DecrementMemory;
                    Store(Z80BusCompilationConstants.Word.Operation, (uint)modify);
                    if (_index != CpuZ80Index.None) Indexed(modify);
                    else
                    {
                        Store(Z80BusCompilationConstants.Word.Address, Load(Z80BusCompilationConstants.Word.HL));
                        Read(Load(Z80BusCompilationConstants.Word.Address), CpuZ80Flow.ReadModifyWrite);
                    }
                    break;
                case 0x02: case 0x12:
                    Dynarec.Value storeAddress = Load(opcode == 0x02 ? Z80BusCompilationConstants.Word.BC : Z80BusCompilationConstants.Word.DE);
                    LatchByteStore(storeAddress);
                    Write(storeAddress, Accumulator);
                    break;
                case 0x0a: case 0x1a:
                    Dynarec.Value readAddress = Load(opcode == 0x0a ? Z80BusCompilationConstants.Word.BC : Z80BusCompilationConstants.Word.DE);
                    LatchNext(readAddress);
                    Store(Z80BusCompilationConstants.Word.RegisterCode, 7);
                    Read(readAddress, CpuZ80Flow.ReadRegister);
                    break;
                case 0x08: Exchange(Z80BusCompilationConstants.Word.AF, Z80BusCompilationConstants.Word.AlternateAF); Retire(); break;
                case 0xd9:
                    Exchange(Z80BusCompilationConstants.Word.BC, Z80BusCompilationConstants.Word.AlternateBC);
                    Exchange(Z80BusCompilationConstants.Word.DE, Z80BusCompilationConstants.Word.AlternateDE);
                    Exchange(Z80BusCompilationConstants.Word.HL, Z80BusCompilationConstants.Word.AlternateHL);
                    Retire();
                    break;
                case 0xeb: Exchange(Z80BusCompilationConstants.Word.DE, Z80BusCompilationConstants.Word.HL); Retire(); break;
                case 0xe3:
                    Store(Z80BusCompilationConstants.Word.TemporaryWord, ActivePair);
                    Read(Load(Z80BusCompilationConstants.Word.SP), CpuZ80Flow.ExchangeLow);
                    break;
                case 0x32: ImmediateWord(CpuZ80Operation.WriteAbsoluteByte); break;
                case 0x3a: ImmediateWord(CpuZ80Operation.ReadAbsoluteByte); break;
                case 0x22: case 0x2a:
                    Store(Z80BusCompilationConstants.Word.PairCode, 2);
                    ImmediateWord(opcode == 0x22 ? CpuZ80Operation.WriteAbsoluteWord
                        : CpuZ80Operation.ReadAbsoluteWord);
                    break;
                case 0xc3: ImmediateWord(CpuZ80Operation.JumpAbsolute); break;
                case 0xe9: Store(Z80BusCompilationConstants.Word.PC, ActivePair); Retire(); break;
                case 0xc9: Pop(CpuZ80Operation.Return); break;
                case 0xd3: case 0xdb:
                    Store(Z80BusCompilationConstants.Word.Operation, (uint)(opcode == 0xd3
                        ? CpuZ80Operation.OutputImmediate : CpuZ80Operation.InputImmediate));
                    Operand(CpuZ80Flow.ImmediateByte);
                    break;
                case 0xf3: Interrupt(Z80BusCompilationConstants.InterruptAction.Disable); Retire(); break;
                case 0xfb: Interrupt(Z80BusCompilationConstants.InterruptAction.Enable); Retire(); break;
                case 0xdd: case 0xfd:
                    Store(Z80BusCompilationConstants.Word.Q, 0);
                    Store(Z80BusCompilationConstants.Word.Index, (uint)(opcode == 0xdd ? CpuZ80Index.IX : CpuZ80Index.IY));
                    Fetch(index: true);
                    break;
                case 0xed:
                    Store(Z80BusCompilationConstants.Word.Index, (uint)CpuZ80Index.None);
                    Fetch(ed: true);
                    break;
                case 0xcb:
                    if (_index != CpuZ80Index.None) Operand(CpuZ80Flow.IndexCbDisplacement);
                    else Fetch(cb: true);
                    break;
                default: Call(Z80BusCompilationConstants.Helper.Unsupported, C(_opcode)); break;
            }
        }
    }
}
