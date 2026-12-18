using System.Buffers.Binary;
using C = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using P = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Peripheral80186Constants;
using T = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private static J.IrBlock CompileContinuation(J.Key key) => new InstructionEmitter(key).Compile();

        private sealed partial class InstructionEmitter
        {
            private byte Opcode => (byte)(_key.Mode >> N.OpcodeKeyShift);
            private byte ModRm => (byte)(_key.Mode >> N.ModRmKeyShift);
            private int AcquiredCount => (byte)(_key.Mode >> N.CountKeyShift);

            private static bool NeedsModRm(byte opcode)
                => opcode < 0x40 && (opcode & C.RegisterMask) < 4
                    || opcode is 0x62 or 0x69 or 0x6b
                    || opcode is >= 0x80 and <= 0x8f
                    || opcode is >= 0xc0 and <= 0xc1 or >= 0xc4 and <= 0xc7
                    || opcode is >= 0xd0 and <= 0xd3 or >= 0xd8 and <= 0xdf
                    || opcode is 0xf6 or 0xf7 or 0xfe or 0xff;

            private void AcquireOpcode()
            {
                J.Value opcode = Fetch();
                J.Value segment = Or(Or(Equal(opcode, Const(0x26)), Equal(opcode, Const(0x2e))),
                    Or(Equal(opcode, Const(0x36)), Equal(opcode, Const(0x3e))));
                J.Value repeat = Or(Equal(opcode, Const(0xf2)), Equal(opcode, Const(0xf3)));
                J.Value locked = Equal(opcode, Const(0xf0));
                J.Value prefix = Or(Or(segment, repeat), locked);
                Store(N.Word.SegmentOverride, _b.Choose(segment,
                    And(ShiftRight(opcode, C.ModRmOperationShift), N.SegmentCount - 1), Load(N.Word.SegmentOverride)));
                Store(N.Word.Repeat, _b.Choose(repeat, opcode, Load(N.Word.Repeat)));
                Store(N.Word.LockPrefix, _b.Choose(locked, Const(1), Load(N.Word.LockPrefix)));
                Store(N.Word.PrefixCycles, Add(Load(N.Word.PrefixCycles), _b.Choose(prefix, Const(T.Prefix), Const(0))));
                Store(N.Word.Opcode, opcode);
                Store(N.Word.Continuation, _b.Choose(prefix, Const((uint)N.Stage.Prefix), Const((uint)N.Stage.Execute)));
            }

            private void ContinuePrefix()
            {
                Call(N.PrefixHelper, [Const(T.Prefix)]);
                J.Value count = Add(Load(N.Word.PrefixCount), Const(1));
                Store(N.Word.PrefixCount, count);
                Store(N.Word.Continuation, _b.Choose(Equal(count, Const(C.PrefixWorkLimit)),
                    Const((uint)N.Stage.PrefixLimit), Const((uint)N.Stage.FetchOpcode)));
            }

            private void ExecuteOpcode()
            {
                byte opcode = Opcode;
                Call(N.StartExecutionHelper, [Const(IsStringInstruction(opcode) ? 1u : 0u)]);
                if (opcode is >= 0xd8 and <= 0xdf)
                    RaiseIf(NonZero(And(Load(N.Word.PeripheralRelocation), P.EscapeTrap)), P.EscapeVector, true, 0);
                if (NeedsModRm(opcode))
                {
                    Store(N.Word.ModRm, Fetch());
                    Next(N.Stage.ModRm);
                    return;
                }
                if (IsStringInstruction(opcode)) { Finish(StringInstruction(opcode)); return; }
                if (opcode == 0xc8)
                {
                    Store(N.Word.Allocation, FetchWord());
                    Store(N.Word.AcquiredCount, And(Fetch(), C.ShiftCountMask));
                    Next(N.Stage.Enter);
                    return;
                }
                if (opcode == 0xd4)
                {
                    Store(N.Word.AcquiredCount, Fetch());
                    Next(N.Stage.Radix);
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
                    J.Value count = opcode < 0xd0 ? Fetch()
                        : opcode < 0xd2 ? Const(1) : ByteRegister(C.Cx);
                    Store(N.Word.AcquiredCount, And(count, C.ShiftCountMask));
                    Next(N.Stage.Shift);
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
                J.Value value = ReadOperand(operand, word);
                int count = AcquiredCount;
                if (count != 0)
                {
                    int operation = ModRm >> C.ModRmOperationShift & C.RegisterMask;
                    J.Value shifted = Apply(Cpu80186Ir.Shift(_b, operation, value, Load(N.Word.Flags), count, word));
                    WriteOperand(operand, shifted, word);
                }
                int cycles = Opcode is 0xd0 or 0xd1
                    ? operand.IsRegister ? T.RegisterShiftOne : T.MemoryShiftOne
                    : (operand.IsRegister ? T.RegisterShiftBase : T.MemoryShiftBase) + count;
                Finish(cycles);
            }

            internal J.IrBlock Compile()
            {
                _b.Checkpoint(_key.Pc, 0);
                switch ((N.Stage)(byte)_key.Mode)
                {
                    case N.Stage.Boundary:
                    {
                        J.Value status = CallValue(N.BeforeHelper, []);
                        _b.Guard(Equal(status, Const(N.BoundaryConsumed)), Destination(), J.Exit.Stopped, 0);
                        break;
                    }
                    case N.Stage.FetchOpcode: AcquireOpcode(); break;
                    case N.Stage.Prefix: ContinuePrefix(); break;
                    case N.Stage.PrefixLimit:
                        Call(N.FinishPrefixesHelper, []);
                        _exit = J.Exit.Stopped;
                        break;
                    case N.Stage.Execute: ExecuteOpcode(); break;
                    case N.Stage.ModRm: ExecuteModRm(); break;
                    case N.Stage.Shift: ExecuteShift(); break;
                    case N.Stage.Enter: Finish(Enter(AcquiredCount)); break;
                    case N.Stage.Radix: Finish(AsciiMultiplyAdjust(AcquiredCount)); break;
                    case N.Stage.Exception:
                        Call(N.InterruptHelper,
                            [Load(N.Word.ExceptionVector), Load(N.Word.ExceptionFault), Const(1), Load(N.Word.InstructionCycles)]);
                        Finish(Load(N.Word.InstructionCycles));
                        break;
                    case N.Stage.Complete: Finish(Load(N.Word.InstructionCycles)); break;
                    case N.Stage.Transfer:
                        TransferControl(Load(N.Word.TransferIp));
                        Finish(Load(N.Word.InstructionCycles));
                        break;
                    default: throw new InvalidOperationException(N.StateError);
                }
                J.Destination destination = Destination();
                Span<byte> identity = stackalloc byte[3 * sizeof(ulong)];
                BinaryPrimitives.WriteUInt64LittleEndian(identity, _key.Pc);
                BinaryPrimitives.WriteUInt64LittleEndian(identity[sizeof(ulong)..], _key.Mode);
                BinaryPrimitives.WriteUInt64LittleEndian(identity[(2 * sizeof(ulong))..], _key.Variant);
                return _b.Finish(new J.Terminal(J.Value.None, destination, destination, 0, _exit), identity, []);
            }
        }
    }
}
