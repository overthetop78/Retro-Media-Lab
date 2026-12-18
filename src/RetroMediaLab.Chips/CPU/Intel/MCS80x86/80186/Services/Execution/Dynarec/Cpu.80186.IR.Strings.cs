using C = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using T = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private J.Value StringInstruction(byte opcode)
            {
                int operation = opcode & ~1;
                int setupCycles = operation switch
                {
                    0xa6 or 0xae => T.RepeatCompareStart,
                    0xaa or 0xac => T.RepeatLoadStoreStart,
                    _ => T.RepeatMoveStart
                };
                J.Value repeated = NonZero(Load(N.Word.Repeat));
                FinishIf(Binary(J.IrOp.And, repeated, Equal(Register(C.Cx), Const(0))), setupCycles);
                bool word = (opcode & 1) != 0;
                uint width = word ? C.StackWordBytes : 1u;
                J.Value source = DataSegment();
                J.Value step = _b.Choose(Has(C.Direction), Sub(Const(0), Const(width)), Const(width));
                J.Value value;
                switch (operation)
                {
                    case 0x6c:
                        value = IoRead(Register(C.Dx), word);
                        MemoryWrite(Physical(Segment(C.Es), Register(C.Di)), value, word);
                        Register(C.Di, Add(Register(C.Di), step));
                        break;
                    case 0x6e:
                        value = MemoryRead(Physical(SegmentValue(source), Register(C.Si)), word);
                        IoWrite(Register(C.Dx), value, word);
                        Register(C.Si, Add(Register(C.Si), step));
                        break;
                    case 0xa4:
                        value = MemoryRead(Physical(SegmentValue(source), Register(C.Si)), word);
                        MemoryWrite(Physical(Segment(C.Es), Register(C.Di)), value, word);
                        Register(C.Si, Add(Register(C.Si), step));
                        Register(C.Di, Add(Register(C.Di), step));
                        break;
                    case 0xa6:
                    {
                        J.Value left = MemoryRead(Physical(SegmentValue(source), Register(C.Si)), word);
                        J.Value right = MemoryRead(Physical(Segment(C.Es), Register(C.Di)), word);
                        Alu(7, left, right, word);
                        Register(C.Si, Add(Register(C.Si), step));
                        Register(C.Di, Add(Register(C.Di), step));
                        break;
                    }
                    case 0xaa:
                        MemoryWrite(Physical(Segment(C.Es), Register(C.Di)), ReadRegister(C.Ax, word), word);
                        Register(C.Di, Add(Register(C.Di), step));
                        break;
                    case 0xac:
                        value = MemoryRead(Physical(SegmentValue(source), Register(C.Si)), word);
                        WriteRegister(C.Ax, value, word);
                        Register(C.Si, Add(Register(C.Si), step));
                        break;
                    case 0xae:
                    {
                        J.Value left = ReadRegister(C.Ax, word);
                        J.Value right = MemoryRead(Physical(Segment(C.Es), Register(C.Di)), word);
                        Alu(7, left, right, word);
                        Register(C.Di, Add(Register(C.Di), step));
                        break;
                    }
                    default:
                        throw new InvalidOperationException(N.StateError);
                }
                repeated = NonZero(Load(N.Word.Repeat));
                J.Value remaining = _b.Choose(repeated, Word(Sub(Register(C.Cx), Const(1))), Register(C.Cx));
                Register(C.Cx, remaining);
                J.Value compareMatches = operation is 0xa6 or 0xae
                    ? Equal(Has(C.Zero), Equal(Load(N.Word.Repeat), Const(0xf3)))
                    : Const(1);
                J.Value again = Binary(J.IrOp.And, Binary(J.IrOp.And, repeated, NonZero(remaining)), compareMatches);
                Store(N.Word.Ip, _b.Choose(again, Load(N.Word.Start), Load(N.Word.Ip)));
                Store(N.Word.RepeatContinuation, _b.Choose(again, Const(1), Load(N.Word.RepeatContinuation)));
                Store(N.Word.RepeatBusLock, _b.Choose(again, Load(N.Word.LockPrefix), Load(N.Word.RepeatBusLock)));
                Store(N.Word.RepeatStart, _b.Choose(again, Load(N.Word.Start), Load(N.Word.RepeatStart)));
                Store(N.Word.RepeatSegment, _b.Choose(again, Segment(C.Cs), Load(N.Word.RepeatSegment)));
                J.Value iterationCycles = operation switch
                {
                    0xa6 => Const(T.StringCompare),
                    0xae => Const(T.StringScan),
                    0xac => _b.Choose(repeated, Const(T.RepeatLoadIteration), Const(T.StringLoad)),
                    0xaa => _b.Choose(repeated, Const(T.RepeatStoreIteration), Const(T.StringStore)),
                    _ => _b.Choose(repeated, Const(T.RepeatMoveIteration), Const(T.StringMove))
                };
                J.Value needsSetup = Binary(J.IrOp.And, repeated, NotBool(Load(N.Word.ContinuingRepeat)));
                return Add(iterationCycles, _b.Choose(needsSetup, Const(checked((uint)setupCycles)), Const(0)));
            }
        }
    }
}
