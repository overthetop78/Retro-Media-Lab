namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static partial class WindowsUnwindEncoding
    {
        private const uint ArmMaximumWords = 0x7ff;
        private const int ArmLengthShift = 2;
        private const int ArmFloatShift = 13;
        private const int ArmIntegerShift = 16;
        private const int ArmChainShift = 21;
        private const int ArmFrameShift = 23;
        private const uint ArmChainedFrame = 3;
        private const uint ArmEntryFlag = 1;
        private const uint ArmFragmentFlag = 2;

        internal static byte[] EncodeArm64Table(UnwindDefinition definition)
        {
            definition.Validate();
            EntryLayout layout = definition.Layout;
            if (layout.Target.Architecture != Architecture.Arm64 ||
                (definition.CodeBytes & (sizeof(uint) - 1)) != 0 ||
                layout.GeneralRegisters.Length != 10 || layout.VectorRegisters.Length != 8 ||
                layout.FrameBytes != 160)
                throw new ArgumentException(MappingErrors.Unwind);
            uint words = checked((uint)definition.CodeBytes / sizeof(uint));
            if (definition.Shape == CodeShape.Entry && words > ArmMaximumWords)
                throw new ArgumentException(MappingErrors.Unwind);
            var table = new CodeBuffer();
            uint offset = 0;
            while (words != 0)
            {
                uint count = Math.Min(words, ArmMaximumWords);
                uint flag = definition.Shape == CodeShape.Entry ? ArmEntryFlag : ArmFragmentFlag;
                uint packed = flag | (count << ArmLengthShift)
                    | ((uint)(layout.VectorRegisters.Length - 1) << ArmFloatShift)
                    | ((uint)layout.GeneralRegisters.Length << ArmIntegerShift)
                    | (ArmChainedFrame << ArmChainShift)
                    | ((uint)(layout.FrameBytes / 16) << ArmFrameShift);
                table.WriteUInt32(offset);
                table.WriteUInt32(packed);
                offset = checked(offset + count * sizeof(uint));
                words -= count;
            }
            return table.ToArray();
        }
    }
}
