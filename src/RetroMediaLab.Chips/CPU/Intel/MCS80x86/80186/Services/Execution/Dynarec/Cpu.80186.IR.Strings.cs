using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186JitConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using Cpu80186Timings = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private Dynarec.Value StringInstruction(byte opcode)
            {
                int operation = opcode & ~1;
                int setupCycles = operation switch
                {
                    0xa6 or 0xae => Cpu80186Timings.RepeatCompareStart,
                    0xaa or 0xac => Cpu80186Timings.RepeatLoadStoreStart,
                    _ => Cpu80186Timings.RepeatMoveStart
                };
                Dynarec.Value repeated = NonZero(Load(Cpu80186JitConstants.Word.Repeat));
                FinishIf(Binary(Dynarec.IrOp.And, repeated, Equal(Register(Cpu80186Constants.Cx), Const(0))), setupCycles);
                bool word = (opcode & 1) != 0;
                uint width = word ? Cpu80186Constants.StackWordBytes : 1u;
                Dynarec.Value source = DataSegment();
                Dynarec.Value step = _b.Choose(Has(Cpu80186Constants.Direction), Sub(Const(0), Const(width)), Const(width));
                Dynarec.Value value;
                switch (operation)
                {
                    case 0x6c:
                        value = IoRead(Register(Cpu80186Constants.Dx), word);
                        MemoryWrite(Physical(Segment(Cpu80186Constants.Es), Register(Cpu80186Constants.Di)), value, word);
                        Register(Cpu80186Constants.Di, Add(Register(Cpu80186Constants.Di), step));
                        break;
                    case 0x6e:
                        value = MemoryRead(Physical(SegmentValue(source), Register(Cpu80186Constants.Si)), word);
                        IoWrite(Register(Cpu80186Constants.Dx), value, word);
                        Register(Cpu80186Constants.Si, Add(Register(Cpu80186Constants.Si), step));
                        break;
                    case 0xa4:
                        value = MemoryRead(Physical(SegmentValue(source), Register(Cpu80186Constants.Si)), word);
                        MemoryWrite(Physical(Segment(Cpu80186Constants.Es), Register(Cpu80186Constants.Di)), value, word);
                        Register(Cpu80186Constants.Si, Add(Register(Cpu80186Constants.Si), step));
                        Register(Cpu80186Constants.Di, Add(Register(Cpu80186Constants.Di), step));
                        break;
                    case 0xa6:
                    {
                        Dynarec.Value left = MemoryRead(Physical(SegmentValue(source), Register(Cpu80186Constants.Si)), word);
                        Dynarec.Value right = MemoryRead(Physical(Segment(Cpu80186Constants.Es), Register(Cpu80186Constants.Di)), word);
                        Alu(7, left, right, word);
                        Register(Cpu80186Constants.Si, Add(Register(Cpu80186Constants.Si), step));
                        Register(Cpu80186Constants.Di, Add(Register(Cpu80186Constants.Di), step));
                        break;
                    }
                    case 0xaa:
                        MemoryWrite(Physical(Segment(Cpu80186Constants.Es), Register(Cpu80186Constants.Di)), ReadRegister(Cpu80186Constants.Ax, word), word);
                        Register(Cpu80186Constants.Di, Add(Register(Cpu80186Constants.Di), step));
                        break;
                    case 0xac:
                        value = MemoryRead(Physical(SegmentValue(source), Register(Cpu80186Constants.Si)), word);
                        WriteRegister(Cpu80186Constants.Ax, value, word);
                        Register(Cpu80186Constants.Si, Add(Register(Cpu80186Constants.Si), step));
                        break;
                    case 0xae:
                    {
                        Dynarec.Value left = ReadRegister(Cpu80186Constants.Ax, word);
                        Dynarec.Value right = MemoryRead(Physical(Segment(Cpu80186Constants.Es), Register(Cpu80186Constants.Di)), word);
                        Alu(7, left, right, word);
                        Register(Cpu80186Constants.Di, Add(Register(Cpu80186Constants.Di), step));
                        break;
                    }
                    default:
                        throw new InvalidOperationException(Cpu80186JitConstants.StateError);
                }
                repeated = NonZero(Load(Cpu80186JitConstants.Word.Repeat));
                Dynarec.Value remaining = _b.Choose(repeated, Word(Sub(Register(Cpu80186Constants.Cx), Const(1))), Register(Cpu80186Constants.Cx));
                Register(Cpu80186Constants.Cx, remaining);
                Dynarec.Value compareMatches = operation is 0xa6 or 0xae
                    ? Equal(Has(Cpu80186Constants.Zero), Equal(Load(Cpu80186JitConstants.Word.Repeat), Const(0xf3)))
                    : Const(1);
                Dynarec.Value again = Binary(Dynarec.IrOp.And, Binary(Dynarec.IrOp.And, repeated, NonZero(remaining)), compareMatches);
                Store(Cpu80186JitConstants.Word.Ip, _b.Choose(again, Load(Cpu80186JitConstants.Word.Start), Load(Cpu80186JitConstants.Word.Ip)));
                Store(Cpu80186JitConstants.Word.RepeatContinuation, _b.Choose(again, Const(1), Load(Cpu80186JitConstants.Word.RepeatContinuation)));
                Store(Cpu80186JitConstants.Word.RepeatBusLock, _b.Choose(again, Load(Cpu80186JitConstants.Word.LockPrefix), Load(Cpu80186JitConstants.Word.RepeatBusLock)));
                Store(Cpu80186JitConstants.Word.RepeatStart, _b.Choose(again, Load(Cpu80186JitConstants.Word.Start), Load(Cpu80186JitConstants.Word.RepeatStart)));
                Store(Cpu80186JitConstants.Word.RepeatSegment, _b.Choose(again, Segment(Cpu80186Constants.Cs), Load(Cpu80186JitConstants.Word.RepeatSegment)));
                Dynarec.Value iterationCycles = operation switch
                {
                    0xa6 => Const(Cpu80186Timings.StringCompare),
                    0xae => Const(Cpu80186Timings.StringScan),
                    0xac => _b.Choose(repeated, Const(Cpu80186Timings.RepeatLoadIteration), Const(Cpu80186Timings.StringLoad)),
                    0xaa => _b.Choose(repeated, Const(Cpu80186Timings.RepeatStoreIteration), Const(Cpu80186Timings.StringStore)),
                    _ => _b.Choose(repeated, Const(Cpu80186Timings.RepeatMoveIteration), Const(Cpu80186Timings.StringMove))
                };
                Dynarec.Value needsSetup = Binary(Dynarec.IrOp.And, repeated, NotBool(Load(Cpu80186JitConstants.Word.ContinuingRepeat)));
                return Add(iterationCycles, _b.Choose(needsSetup, Const(checked((uint)setupCycles)), Const(0)));
            }
        }
    }
}
