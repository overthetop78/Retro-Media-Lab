using System.Buffers.Binary;
using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186JitConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using Peripheral80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Peripheral80186Constants;
using Cpu80186Timings = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private static Dynarec.IrBlock CompileContinuation(Dynarec.Key key) => new InstructionEmitter(key).Compile();

        private sealed partial class InstructionEmitter
        {
            private byte Opcode => (byte)(_key.Mode >> Cpu80186JitConstants.OpcodeKeyShift);
            private byte ModRm => (byte)(_key.Mode >> Cpu80186JitConstants.ModRmKeyShift);
            private int AcquiredCount => (byte)(_key.Mode >> Cpu80186JitConstants.CountKeyShift);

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
                Store(Cpu80186JitConstants.Word.SegmentOverride, _b.Choose(segment,
                    And(ShiftRight(opcode, Cpu80186Constants.ModRmOperationShift), Cpu80186JitConstants.SegmentCount - 1), Load(Cpu80186JitConstants.Word.SegmentOverride)));
                Store(Cpu80186JitConstants.Word.Repeat, _b.Choose(repeat, opcode, Load(Cpu80186JitConstants.Word.Repeat)));
                Store(Cpu80186JitConstants.Word.LockPrefix, _b.Choose(locked, Const(1), Load(Cpu80186JitConstants.Word.LockPrefix)));
                Store(Cpu80186JitConstants.Word.PrefixCycles, Add(Load(Cpu80186JitConstants.Word.PrefixCycles), _b.Choose(prefix, Const(Cpu80186Timings.Prefix), Const(0))));
                Store(Cpu80186JitConstants.Word.Opcode, opcode);
                Store(Cpu80186JitConstants.Word.Continuation, _b.Choose(prefix, Const((uint)Cpu80186JitConstants.Stage.Prefix), Const((uint)Cpu80186JitConstants.Stage.Execute)));
            }

            private void ContinuePrefix()
            {
                Call(Cpu80186JitConstants.PrefixHelper, [Const(Cpu80186Timings.Prefix)]);
                Dynarec.Value count = Add(Load(Cpu80186JitConstants.Word.PrefixCount), Const(1));
                Store(Cpu80186JitConstants.Word.PrefixCount, count);
                Store(Cpu80186JitConstants.Word.Continuation, _b.Choose(Equal(count, Const(Cpu80186Constants.PrefixWorkLimit)),
                    Const((uint)Cpu80186JitConstants.Stage.PrefixLimit), Const((uint)Cpu80186JitConstants.Stage.FetchOpcode)));
            }

            private void ExecuteOpcode()
            {
                byte opcode = Opcode;
                Call(Cpu80186JitConstants.StartExecutionHelper, [Const(IsStringInstruction(opcode) ? 1u : 0u)]);
                if (opcode is >= 0xd8 and <= 0xdf)
                    RaiseIf(NonZero(And(Load(Cpu80186JitConstants.Word.PeripheralRelocation), Peripheral80186Constants.EscapeTrap)), Peripheral80186Constants.EscapeVector, true, 0);
                if (NeedsModRm(opcode))
                {
                    Store(Cpu80186JitConstants.Word.ModRm, Fetch());
                    Next(Cpu80186JitConstants.Stage.ModRm);
                    return;
                }
                if (IsStringInstruction(opcode)) { Finish(StringInstruction(opcode)); return; }
                if (opcode == 0xc8)
                {
                    Store(Cpu80186JitConstants.Word.Allocation, FetchWord());
                    Store(Cpu80186JitConstants.Word.AcquiredCount, And(Fetch(), Cpu80186Constants.ShiftCountMask));
                    Next(Cpu80186JitConstants.Stage.Enter);
                    return;
                }
                if (opcode == 0xd4)
                {
                    Store(Cpu80186JitConstants.Word.AcquiredCount, Fetch());
                    Next(Cpu80186JitConstants.Stage.Radix);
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
                    Store(Cpu80186JitConstants.Word.AcquiredCount, And(count, Cpu80186Constants.ShiftCountMask));
                    Next(Cpu80186JitConstants.Stage.Shift);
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
                    Dynarec.Value shifted = Apply(Cpu80186Ir.Shift(_b, operation, value, Load(Cpu80186JitConstants.Word.Flags), count, word));
                    WriteOperand(operand, shifted, word);
                }
                int cycles = Opcode is 0xd0 or 0xd1
                    ? operand.IsRegister ? Cpu80186Timings.RegisterShiftOne : Cpu80186Timings.MemoryShiftOne
                    : (operand.IsRegister ? Cpu80186Timings.RegisterShiftBase : Cpu80186Timings.MemoryShiftBase) + count;
                Finish(cycles);
            }

            internal Dynarec.IrBlock Compile()
            {
                _b.Checkpoint(_key.Pc, 0);
                switch ((Cpu80186JitConstants.Stage)(byte)_key.Mode)
                {
                    case Cpu80186JitConstants.Stage.Boundary:
                    {
                        Dynarec.Value status = CallValue(Cpu80186JitConstants.BeforeHelper, []);
                        _b.Guard(Equal(status, Const(Cpu80186JitConstants.BoundaryConsumed)), Destination(), Dynarec.Exit.Stopped, 0);
                        break;
                    }
                    case Cpu80186JitConstants.Stage.FetchOpcode: AcquireOpcode(); break;
                    case Cpu80186JitConstants.Stage.Prefix: ContinuePrefix(); break;
                    case Cpu80186JitConstants.Stage.PrefixLimit:
                        Call(Cpu80186JitConstants.FinishPrefixesHelper, []);
                        _exit = Dynarec.Exit.Stopped;
                        break;
                    case Cpu80186JitConstants.Stage.Execute: ExecuteOpcode(); break;
                    case Cpu80186JitConstants.Stage.ModRm: ExecuteModRm(); break;
                    case Cpu80186JitConstants.Stage.Shift: ExecuteShift(); break;
                    case Cpu80186JitConstants.Stage.Enter: Finish(Enter(AcquiredCount)); break;
                    case Cpu80186JitConstants.Stage.Radix: Finish(AsciiMultiplyAdjust(AcquiredCount)); break;
                    case Cpu80186JitConstants.Stage.Exception:
                        Call(Cpu80186JitConstants.InterruptHelper,
                            [Load(Cpu80186JitConstants.Word.ExceptionVector), Load(Cpu80186JitConstants.Word.ExceptionFault), Const(1), Load(Cpu80186JitConstants.Word.InstructionCycles)]);
                        Finish(Load(Cpu80186JitConstants.Word.InstructionCycles));
                        break;
                    case Cpu80186JitConstants.Stage.Complete: Finish(Load(Cpu80186JitConstants.Word.InstructionCycles)); break;
                    case Cpu80186JitConstants.Stage.Transfer:
                        TransferControl(Load(Cpu80186JitConstants.Word.TransferIp));
                        Finish(Load(Cpu80186JitConstants.Word.InstructionCycles));
                        break;
                    default: throw new InvalidOperationException(Cpu80186JitConstants.StateError);
                }
                Dynarec.Destination destination = Destination();
                Span<byte> identity = stackalloc byte[3 * sizeof(ulong)];
                BinaryPrimitives.WriteUInt64LittleEndian(identity, _key.Pc);
                BinaryPrimitives.WriteUInt64LittleEndian(identity[sizeof(ulong)..], _key.Mode);
                BinaryPrimitives.WriteUInt64LittleEndian(identity[(2 * sizeof(ulong))..], _key.Variant);
                return _b.Finish(new Dynarec.Terminal(Dynarec.Value.None, destination, destination, 0, _exit), identity, []);
            }
        }
    }
}
