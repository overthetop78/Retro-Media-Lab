using C = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private readonly record struct OperandRef(
                bool IsRegister, int Index, J.Value SegmentIndex, J.Value Offset);

            private J.Value SegmentValue(J.Value index)
                => _b.Choose(Equal(index, Const(C.Es)), Segment(C.Es),
                    _b.Choose(Equal(index, Const(C.Cs)), Segment(C.Cs),
                        _b.Choose(Equal(index, Const(C.Ss)), Segment(C.Ss), Segment(C.Ds))));

            private J.Value DataSegment(int fallback = C.Ds)
            {
                J.Value selected = Load(N.Word.SegmentOverride);
                return _b.Choose(Binary(J.IrOp.LessSigned, selected, Const(0)), Const(checked((uint)fallback)), selected);
            }

            private J.Value Physical(J.Value segment, J.Value offset)
                => And(Add(ShiftLeft(segment, N.NibbleBits), Word(offset)), C.AddressMask);

            private J.Value OperandPhysical(OperandRef operand, int displacement = 0)
            {
                J.Value physical = Physical(SegmentValue(operand.SegmentIndex), operand.Offset);
                return displacement == 0 ? physical
                    : And(Add(physical, Const(checked((uint)displacement))), C.AddressMask);
            }

            private OperandRef Decode(byte modrm)
            {
                int mode = modrm >> (N.ByteBits - 2);
                int rm = modrm & C.RegisterMask;
                if (mode == 3) return new(true, rm, Const(0), Const(0));
                bool useBp = rm is 2 or 3 || rm == 6 && mode != 0;
                J.Value offset = rm switch
                {
                    0 => Add(Register(C.Bx), Register(C.Si)),
                    1 => Add(Register(C.Bx), Register(C.Di)),
                    2 => Add(Register(C.Bp), Register(C.Si)),
                    3 => Add(Register(C.Bp), Register(C.Di)),
                    4 => Register(C.Si),
                    5 => Register(C.Di),
                    6 => mode == 0 ? FetchWord() : Register(C.Bp),
                    _ => Register(C.Bx)
                };
                if (mode == 1) offset = Add(offset, SignedByte(Fetch()));
                else if (mode == 2) offset = Add(offset, FetchWord());
                return new(false, 0, DataSegment(useBp ? C.Ss : C.Ds), Word(offset));
            }

            private void SaveOperand(OperandRef operand)
            {
                Store(N.Word.OperandRegister, Const(operand.IsRegister ? 1u : 0u));
                Store(N.Word.OperandSegment, operand.SegmentIndex);
                Store(N.Word.OperandOffset, operand.Offset);
            }

            private OperandRef SavedOperand(byte modrm)
                => new((modrm >> (N.ByteBits - 2)) == 3, modrm & C.RegisterMask,
                    Load(N.Word.OperandSegment), Load(N.Word.OperandOffset));

            private J.Value ReadOperand(OperandRef operand, bool word)
                => operand.IsRegister ? ReadRegister(operand.Index, word)
                    : MemoryRead(OperandPhysical(operand), word);

            private void WriteOperand(OperandRef operand, J.Value value, bool word)
            {
                if (operand.IsRegister) WriteRegister(operand.Index, value, word);
                else MemoryWrite(OperandPhysical(operand), value, word);
            }

            private J.Value ReadOperandWord(OperandRef operand, int displacement)
                => MemoryRead(OperandPhysical(operand, displacement), true);

            private OperandRef DirectOperand(J.Value offset)
                => new(false, 0, DataSegment(), Word(offset));
        }
    }
}
