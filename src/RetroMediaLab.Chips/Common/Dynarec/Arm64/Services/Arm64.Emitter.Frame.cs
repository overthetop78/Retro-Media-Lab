namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Arm64
{
    internal sealed partial class Emitter
    {
        public void PushPair(Register first, Register second, int frameBytes)
        {
            if (frameBytes <= 0 || frameBytes % FrameEncoding.StackAlignment != 0)
                throw new ArgumentOutOfRangeException(nameof(frameBytes));
            EmitFramePair(FrameEncoding.StorePairPre, Reg(first), Reg(second),
                Register.Sp, checked(-frameBytes));
        }

        public void PopPair(Register first, Register second, int frameBytes)
        {
            if (frameBytes <= 0 || frameBytes % FrameEncoding.StackAlignment != 0 || first == second)
                throw new ArgumentOutOfRangeException(nameof(frameBytes));
            EmitFramePair(FrameEncoding.LoadPairPost, Reg(first), Reg(second), Register.Sp, frameBytes);
        }

        public void StorePair(Register first, Register second, Register @base, int offset)
            => EmitFramePair(FrameEncoding.StorePairGeneral, Reg(first), Reg(second), @base, offset);

        public void LoadPair(Register @base, int offset, Register first, Register second)
        {
            if (first == second)
                throw new ArgumentException(Native.MappingErrors.Unwind);
            EmitFramePair(FrameEncoding.LoadPairGeneral, Reg(first), Reg(second), @base, offset);
        }

        public void StoreDoublePair(int first, int second, Register @base, int offset)
            => EmitFramePair(FrameEncoding.StorePairDouble, Vector(first), Vector(second), @base, offset);

        public void LoadDoublePair(Register @base, int offset, int first, int second)
        {
            if (first == second)
                throw new ArgumentException(Native.MappingErrors.Unwind);
            EmitFramePair(FrameEncoding.LoadPairDouble, Vector(first), Vector(second), @base, offset);
        }

        private void EmitFramePair(uint opcode, uint first, uint second, Register @base, int offset)
        {
            if (@base == Register.Zero || offset % FrameEncoding.PairScale != 0)
                throw new ArgumentOutOfRangeException(nameof(offset));
            int scaled = offset / FrameEncoding.PairScale;
            if (scaled is < FrameEncoding.PairMin or > FrameEncoding.PairMax)
                throw new ArgumentOutOfRangeException(nameof(offset));
            Word(opcode |
                ((unchecked((uint)scaled) & FrameEncoding.PairMask) << FrameEncoding.PairImmediateShift) |
                (second << FrameEncoding.PairSecondShift) |
                (Reg(@base, true) << FrameEncoding.BaseShift) | first);
        }

        public void ReadFpcr(Register destination) => Word(FrameEncoding.ReadFpcr | Reg(destination));
        public void ReadFpsr(Register destination) => Word(FrameEncoding.ReadFpsr | Reg(destination));
        public void WriteFpcr(Register source) => Word(FrameEncoding.WriteFpcr | Reg(source));
        public void WriteFpsr(Register source) => Word(FrameEncoding.WriteFpsr | Reg(source));
    }
}
