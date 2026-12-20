using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private readonly record struct OperandRef(
                bool IsRegister, int Index, Dynarec.Value SegmentIndex, Dynarec.Value Offset);

            private Dynarec.Value SegmentValue(Dynarec.Value index)
                => Choose(Equal(index, Const(Cpu80186Constants.Es)), Segment(Cpu80186Constants.Es),
                    Choose(Equal(index, Const(Cpu80186Constants.Cs)), Segment(Cpu80186Constants.Cs),
                        Choose(Equal(index, Const(Cpu80186Constants.Ss)), Segment(Cpu80186Constants.Ss), Segment(Cpu80186Constants.Ds))));

            private Dynarec.Value DataSegment(int fallback = Cpu80186Constants.Ds)
            {
                Dynarec.Value selected = Load(Cpu80186CompilationConstants.Word.SegmentOverride);
                return Choose(Binary(Dynarec.IrOp.LessSigned, selected, Const(0)), Const(checked((uint)fallback)), selected);
            }

            private Dynarec.Value Physical(Dynarec.Value segment, Dynarec.Value offset)
                => And(Add(ShiftLeft(segment, Cpu80186CompilationConstants.NibbleBits), Word(offset)), Cpu80186Constants.AddressMask);

            private Dynarec.Value OperandPhysical(OperandRef operand, int displacement = 0)
            {
                Dynarec.Value physical = Physical(SegmentValue(operand.SegmentIndex), operand.Offset);
                return displacement == 0 ? physical
                    : And(Add(physical, Const(checked((uint)displacement))), Cpu80186Constants.AddressMask);
            }

            private OperandRef Decode(byte modrm)
            {
                int mode = modrm >> (Cpu80186CompilationConstants.ByteBits - 2);
                int rm = modrm & Cpu80186Constants.RegisterMask;
                if (mode == 3) return new(true, rm, Const(0), Const(0));
                bool useBp = rm is 2 or 3 || rm == 6 && mode != 0;
                Dynarec.Value offset = rm switch
                {
                    0 => Add(Register(Cpu80186Constants.Bx), Register(Cpu80186Constants.Si)),
                    1 => Add(Register(Cpu80186Constants.Bx), Register(Cpu80186Constants.Di)),
                    2 => Add(Register(Cpu80186Constants.Bp), Register(Cpu80186Constants.Si)),
                    3 => Add(Register(Cpu80186Constants.Bp), Register(Cpu80186Constants.Di)),
                    4 => Register(Cpu80186Constants.Si),
                    5 => Register(Cpu80186Constants.Di),
                    6 => mode == 0 ? FetchWord() : Register(Cpu80186Constants.Bp),
                    _ => Register(Cpu80186Constants.Bx)
                };
                if (mode == 1) offset = Add(offset, SignedByte(Fetch()));
                else if (mode == 2) offset = Add(offset, FetchWord());
                return new(false, 0, DataSegment(useBp ? Cpu80186Constants.Ss : Cpu80186Constants.Ds), Word(offset));
            }

            private void SaveOperand(OperandRef operand)
            {
                Store(Cpu80186CompilationConstants.Word.OperandRegister, Const(operand.IsRegister ? 1u : 0u));
                Store(Cpu80186CompilationConstants.Word.OperandSegment, operand.SegmentIndex);
                Store(Cpu80186CompilationConstants.Word.OperandOffset, operand.Offset);
            }

            private OperandRef SavedOperand(byte modrm)
                => new((modrm >> (Cpu80186CompilationConstants.ByteBits - 2)) == 3, modrm & Cpu80186Constants.RegisterMask,
                    Load(Cpu80186CompilationConstants.Word.OperandSegment), Load(Cpu80186CompilationConstants.Word.OperandOffset));

            private Dynarec.Value ReadOperand(OperandRef operand, bool word)
                => operand.IsRegister ? ReadRegister(operand.Index, word)
                    : MemoryRead(OperandPhysical(operand), word);

            private void WriteOperand(OperandRef operand, Dynarec.Value value, bool word)
            {
                if (operand.IsRegister) WriteRegister(operand.Index, value, word);
                else MemoryWrite(OperandPhysical(operand), value, word);
            }

            private Dynarec.Value ReadOperandWord(OperandRef operand, int displacement)
                => MemoryRead(OperandPhysical(operand, displacement), true);

            private OperandRef DirectOperand(Dynarec.Value offset)
                => new(false, 0, DataSegment(), Word(offset));
        }
    }
}
