using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
using Peripheral80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Peripheral80186Constants;
using Cpu80186Timings = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private static Dynarec.IrRegion CompileContinuation(Dynarec.TranslationLocation key) => new InstructionEmitter(key).Compile();

        private sealed partial class InstructionEmitter
        {
            private byte Opcode => (byte)(_key.Mode >> Cpu80186CompilationConstants.OpcodeKeyShift);
            private byte ModRm => (byte)(_key.Mode >> Cpu80186CompilationConstants.ModRmKeyShift);
            private int AcquiredCount => (byte)(_key.Mode >> Cpu80186CompilationConstants.CountKeyShift);

            private static bool NeedsModRm(byte opcode)
                => opcode < 0x40 && (opcode & Cpu80186Constants.RegisterMask) < 4
                    || opcode is 0x62 or 0x69 or 0x6b
                    || opcode is >= 0x80 and <= 0x8f
                    || opcode is >= 0xc0 and <= 0xc1 or >= 0xc4 and <= 0xc7
                    || opcode is >= 0xd0 and <= 0xd3 or >= 0xd8 and <= 0xdf
                    || opcode is 0xf6 or 0xf7 or 0xfe or 0xff;

            private void AcquireOpcode()
            {
                Dynarec.Value opcode = Fetch();
                Dynarec.Value segment = Or(Or(Equal(opcode, Const(0x26)), Equal(opcode, Const(0x2e))),
                    Or(Equal(opcode, Const(0x36)), Equal(opcode, Const(0x3e))));
                Dynarec.Value repeat = Or(Equal(opcode, Const(0xf2)), Equal(opcode, Const(0xf3)));
                Dynarec.Value locked = Equal(opcode, Const(0xf0));
                Dynarec.Value prefix = Or(Or(segment, repeat), locked);
                Store(Cpu80186CompilationConstants.Word.SegmentOverride, Choose(segment,
                    And(ShiftRight(opcode, Cpu80186Constants.ModRmOperationShift), Cpu80186CompilationConstants.SegmentCount - 1), Load(Cpu80186CompilationConstants.Word.SegmentOverride)));
                Store(Cpu80186CompilationConstants.Word.Repeat, Choose(repeat, opcode, Load(Cpu80186CompilationConstants.Word.Repeat)));
                Store(Cpu80186CompilationConstants.Word.LockPrefix, Choose(locked, Const(1), Load(Cpu80186CompilationConstants.Word.LockPrefix)));
                Store(Cpu80186CompilationConstants.Word.PrefixCycles, Add(Load(Cpu80186CompilationConstants.Word.PrefixCycles), Choose(prefix, Const(Cpu80186Timings.Prefix), Const(0))));
                Store(Cpu80186CompilationConstants.Word.Opcode, opcode);
                Store(Cpu80186CompilationConstants.Word.Continuation, Choose(prefix, Const((uint)Cpu80186CompilationConstants.Stage.Prefix), Const((uint)Cpu80186CompilationConstants.Stage.Execute)));
            }

            private void ContinuePrefix()
            {
                Call(Cpu80186CompilationConstants.PrefixHelper, [Const(Cpu80186Timings.Prefix)]);
                Dynarec.Value count = Add(Load(Cpu80186CompilationConstants.Word.PrefixCount), Const(1));
                Store(Cpu80186CompilationConstants.Word.PrefixCount, count);
                Store(Cpu80186CompilationConstants.Word.Continuation, Choose(Equal(count, Const(Cpu80186Constants.PrefixWorkLimit)),
                    Const((uint)Cpu80186CompilationConstants.Stage.PrefixLimit), Const((uint)Cpu80186CompilationConstants.Stage.FetchOpcode)));
            }

            private void ExecuteOpcode()
            {
                byte opcode = Opcode;
                Call(Cpu80186CompilationConstants.StartExecutionHelper, [Const(IsStringInstruction(opcode) ? 1u : 0u)]);
                if (opcode is >= 0xd8 and <= 0xdf)
                    RaiseIf(NonZero(And(Load(Cpu80186CompilationConstants.Word.PeripheralRelocation), Peripheral80186Constants.EscapeTrap)), Peripheral80186Constants.EscapeVector, true, 0);
                if (NeedsModRm(opcode))
                {
                    Store(Cpu80186CompilationConstants.Word.ModRm, Fetch());
                    Next(Cpu80186CompilationConstants.Stage.ModRm);
                    return;
                }
                if (IsStringInstruction(opcode)) { Finish(StringInstruction(opcode)); return; }
                if (opcode == 0xc8)
                {
                    Store(Cpu80186CompilationConstants.Word.Allocation, FetchWord());
                    Store(Cpu80186CompilationConstants.Word.AcquiredCount, And(Fetch(), Cpu80186Constants.ShiftCountMask));
                    Next(Cpu80186CompilationConstants.Stage.Enter);
                    return;
                }
                if (opcode == 0xd4)
                {
                    Store(Cpu80186CompilationConstants.Word.AcquiredCount, Fetch());
                    Next(Cpu80186CompilationConstants.Stage.Radix);
                    return;
                }
                Finish(SimpleInstruction(opcode));
            }

            private void ExecuteModRm()
            {
                byte opcode = Opcode;
                byte modrm = ModRm;
                OperandRef operand = Decode(modrm);
                SaveOperand(operand);
                if (opcode is 0xc0 or 0xc1 or >= 0xd0 and <= 0xd3)
                {
                    Dynarec.Value count = opcode < 0xd0 ? Fetch()
                        : opcode < 0xd2 ? Const(1) : ByteRegister(Cpu80186Constants.Cx);
                    Store(Cpu80186CompilationConstants.Word.AcquiredCount, And(count, Cpu80186Constants.ShiftCountMask));
                    Next(Cpu80186CompilationConstants.Stage.Shift);
                    return;
                }
                if (opcode < 0x40) Finish(ArithmeticInstruction(opcode, modrm, operand));
                else if (opcode is >= 0x80 and <= 0x83) Finish(ImmediateArithmetic(opcode, modrm, operand));
                else if (opcode is 0xf6 or 0xf7) Finish(UnaryGroup(opcode, modrm, operand));
                else if (opcode is 0xfe or 0xff) Finish(GroupFive(opcode, modrm, operand));
                else Finish(MemoryInstruction(opcode, modrm, operand));
            }

            private void ExecuteShift()
            {
                bool word = (Opcode & 1) != 0;
                OperandRef operand = SavedOperand(ModRm);
                Dynarec.Value value = ReadOperand(operand, word);
                int count = AcquiredCount;
                if (count != 0)
                {
                    int operation = ModRm >> Cpu80186Constants.ModRmOperationShift & Cpu80186Constants.RegisterMask;
                    Dynarec.Value shifted = Apply(Cpu80186CompilationArithmetic.Shift(_b, operation, value, Load(Cpu80186CompilationConstants.Word.Flags), count, word));
                    WriteOperand(operand, shifted, word);
                }
                int cycles = Opcode is 0xd0 or 0xd1
                    ? operand.IsRegister ? Cpu80186Timings.RegisterShiftOne : Cpu80186Timings.MemoryShiftOne
                    : (operand.IsRegister ? Cpu80186Timings.RegisterShiftBase : Cpu80186Timings.MemoryShiftBase) + count;
                Finish(cycles);
            }

            internal Dynarec.IrRegion Compile()
            {
                switch ((Cpu80186CompilationConstants.Stage)(byte)_key.Mode)
                {
                    case Cpu80186CompilationConstants.Stage.Boundary:
                    {
                        Dynarec.Value status = CallValue(Cpu80186CompilationConstants.BeforeHelper, []);
                        Guard(Equal(status, Const(Cpu80186CompilationConstants.BoundaryConsumed)), Destination(), Dynarec.ExitReason.Stop, 0);
                        break;
                    }
                    case Cpu80186CompilationConstants.Stage.FetchOpcode: AcquireOpcode(); break;
                    case Cpu80186CompilationConstants.Stage.Prefix: ContinuePrefix(); break;
                    case Cpu80186CompilationConstants.Stage.PrefixLimit:
                        Call(Cpu80186CompilationConstants.FinishPrefixesHelper, []);
                        _exit = Dynarec.ExitReason.Stop;
                        break;
                    case Cpu80186CompilationConstants.Stage.Execute: ExecuteOpcode(); break;
                    case Cpu80186CompilationConstants.Stage.ModRm: ExecuteModRm(); break;
                    case Cpu80186CompilationConstants.Stage.Shift: ExecuteShift(); break;
                    case Cpu80186CompilationConstants.Stage.Enter: Finish(Enter(AcquiredCount)); break;
                    case Cpu80186CompilationConstants.Stage.Radix: Finish(AsciiMultiplyAdjust(AcquiredCount)); break;
                    case Cpu80186CompilationConstants.Stage.Exception:
                        Call(Cpu80186CompilationConstants.InterruptHelper,
                            [Load(Cpu80186CompilationConstants.Word.ExceptionVector), Load(Cpu80186CompilationConstants.Word.ExceptionFault), Const(1), Load(Cpu80186CompilationConstants.Word.InstructionCycles)]);
                        Finish(Load(Cpu80186CompilationConstants.Word.InstructionCycles));
                        break;
                    case Cpu80186CompilationConstants.Stage.Complete: Finish(Load(Cpu80186CompilationConstants.Word.InstructionCycles)); break;
                    case Cpu80186CompilationConstants.Stage.Transfer:
                        TransferControl(Load(Cpu80186CompilationConstants.Word.TransferIp));
                        Finish(Load(Cpu80186CompilationConstants.Word.InstructionCycles));
                        break;
                    default: throw new InvalidOperationException(Cpu80186CompilationConstants.StateError);
                }
                ChargeContinuation();
                _b.Exit(_exit, Destination());
                _b.AddDependency(new(Cpu80186CompilationConstants.CodeSpace, _key.Pc, 1, _key.Mode));
                return _b.Finish(_entry);
            }
        }
    }
}
