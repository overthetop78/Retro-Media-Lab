namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static partial class WindowsArm64Unwind
    {
        internal static byte[] Encode(NativeImage image)
        {
            if (image.Layout.Target.Architecture != HostArchitecture.Arm64 || image.Bytes <= 0 ||
                image.Bytes % ArmEncoding.InstructionBytes != 0 ||
                image.Bytes / ArmEncoding.InstructionBytes > ArmUnwindEncoding.MaximumFunctionWords)
                throw Errors.Create(ErrorCode.Unwind);
            var codes = new CodeBuffer();
            if (image.PrologueBytes == 0)
            {
                // No physical prolog in a linked region: describe its inherited frame.
                codes.Byte(ArmUnwindEncoding.EndChain);
                for (int i = image.Frame.Length - 1; i >= 0; i--) Action(codes, image.Frame[i]);
            }
            else
            {
                int next = image.PrologueBytes;
                for (int i = image.Frame.Length - 1; i >= 0; i--)
                {
                    FrameAction action = image.Frame[i];
                    if (action.CodeOffset <= 0 || action.CodeOffset > next ||
                        action.CodeOffset % ArmEncoding.InstructionBytes != 0) throw Errors.Create(ErrorCode.Unwind);
                    while (next > action.CodeOffset)
                    { codes.Byte(ArmUnwindEncoding.Nop); next -= ArmEncoding.InstructionBytes; }
                    Action(codes, action); next -= ArmEncoding.InstructionBytes;
                }
                while (next > 0) { codes.Byte(ArmUnwindEncoding.Nop); next -= ArmEncoding.InstructionBytes; }
            }
            codes.Byte(ArmUnwindEncoding.End);
            int epilogIndex = codes.Position;
            bool epilog = image.EpilogueOffset >= 0;
            if (epilog)
            {
                if (image.EpilogueOffset % ArmEncoding.InstructionBytes != 0 || image.EpilogueOffset >= image.Bytes ||
                    epilogIndex > ArmUnwindEncoding.MaximumEpilogIndex) throw Errors.Create(ErrorCode.Unwind);
                int next = image.EpilogueOffset + ArmEncoding.InstructionBytes;
                foreach (FrameAction action in image.Epilogue)
                {
                    if (action.CodeOffset < next || action.CodeOffset % ArmEncoding.InstructionBytes != 0)
                        throw Errors.Create(ErrorCode.Unwind);
                    while (next < action.CodeOffset)
                    { codes.Byte(ArmUnwindEncoding.Nop); next += ArmEncoding.InstructionBytes; }
                    Action(codes, action); next += ArmEncoding.InstructionBytes;
                }
                // RET is the final instruction of the entry image.
                while (next < image.Bytes)
                { codes.Byte(ArmUnwindEncoding.Nop); next += ArmEncoding.InstructionBytes; }
                if (next != image.Bytes) throw Errors.Create(ErrorCode.Unwind);
                codes.Byte(ArmUnwindEncoding.End);
            }
            codes.Align(UnwindEncoding.RecordAlignment);
            byte[] operations = codes.Finish();
            int words = operations.Length / UnwindEncoding.RecordAlignment;
            if (words > ArmUnwindEncoding.MaximumExtendedCodeWords) throw Errors.Create(ErrorCode.Unwind);
            bool extended = words > ArmUnwindEncoding.MaximumInlineCodeWords;
            var data = new CodeBuffer();
            uint header = checked((uint)(image.Bytes / ArmEncoding.InstructionBytes));
            if (!extended)
                header |= ((epilog ? 1u : 0u) << ArmUnwindEncoding.EpilogCountShift) |
                    ((uint)words << ArmUnwindEncoding.CodeWordsShift);
            data.UInt32(header);
            if (extended)
                data.UInt32((epilog ? 1u : 0u) | ((uint)words << ArmUnwindEncoding.ExtendedCodeWordsShift));
            if (epilog)
                data.UInt32((uint)(image.EpilogueOffset / ArmEncoding.InstructionBytes) |
                    ((uint)epilogIndex << ArmUnwindEncoding.EpilogCountShift));
            foreach (byte value in operations) data.Byte(value);
            return data.Finish();
        }

        private static void Action(CodeBuffer data, FrameAction action)
        {
            switch (action.Kind)
            {
                case FrameActionKind.SetFrame:
                    if (action.Register != Limits.Arm64FrameRegister || action.StackOffset != 0)
                        throw Errors.Create(ErrorCode.Unwind);
                    data.Byte(ArmUnwindEncoding.SetFrame); return;
                case FrameActionKind.PushPairGeneral:
                case FrameActionKind.PopPairGeneral:
                    if (action.Bytes != Limits.StackAlignment || action.OtherRegister != action.Register + 1)
                        throw Errors.Create(ErrorCode.Unwind);
                    if (action.Register == Limits.Arm64FrameRegister)
                        data.Byte((byte)(ArmUnwindEncoding.SaveFpLrPre |
                            (action.Bytes / sizeof(ulong) - 1)));
                    else
                    {
                        if (action.Register < ArmUnwindEncoding.FirstInteger || action.Register > ArmUnwindEncoding.LastIntegerPair)
                            throw Errors.Create(ErrorCode.Unwind);
                        int register = action.Register - ArmUnwindEncoding.FirstInteger;
                        data.Byte((byte)(ArmUnwindEncoding.SaveIntegerPairPre | (register >> ArmUnwindEncoding.RegisterHighShift)));
                        data.Byte((byte)(((register & ArmUnwindEncoding.RegisterLowMask) << ArmUnwindEncoding.RegisterLowShift) |
                            (action.Bytes / sizeof(ulong) - 1)));
                    }
                    return;
                case FrameActionKind.SaveVectorPair:
                case FrameActionKind.RestoreVectorPair:
                    if (action.Bytes != Limits.StackAlignment || action.OtherRegister != action.Register + 1 ||
                        action.Register < ArmUnwindEncoding.FirstVector || action.Register > ArmUnwindEncoding.LastVectorPair ||
                        action.StackOffset < 0 || action.StackOffset % sizeof(ulong) != 0 ||
                        action.StackOffset / sizeof(ulong) > ArmUnwindEncoding.MaximumPairOffset)
                        throw Errors.Create(ErrorCode.Unwind);
                    int vector = action.Register - ArmUnwindEncoding.FirstVector;
                    data.Byte((byte)(ArmUnwindEncoding.SaveVectorPair | (vector >> ArmUnwindEncoding.RegisterHighShift)));
                    data.Byte((byte)(((vector & ArmUnwindEncoding.RegisterLowMask) << ArmUnwindEncoding.RegisterLowShift) |
                        (action.StackOffset / sizeof(ulong))));
                    return;
                case FrameActionKind.Allocate:
                case FrameActionKind.Release:
                    if (action.Bytes <= 0 || action.Bytes % ArmUnwindEncoding.UnitBytes != 0)
                        throw Errors.Create(ErrorCode.Unwind);
                    int units = action.Bytes / ArmUnwindEncoding.UnitBytes;
                    if (units < ArmUnwindEncoding.SmallUnits) data.Byte((byte)units);
                    else if (units < ArmUnwindEncoding.MediumUnits)
                    {
                        data.Byte((byte)(ArmUnwindEncoding.AllocateMedium | (units >> ArmUnwindEncoding.HighByteShift)));
                        data.Byte(unchecked((byte)units));
                    }
                    else if (units < ArmUnwindEncoding.LargeUnits)
                    {
                        data.Byte(ArmUnwindEncoding.AllocateLarge);
                        data.Byte((byte)(units >> ArmUnwindEncoding.HighWordShift));
                        data.Byte(unchecked((byte)(units >> ArmUnwindEncoding.HighByteShift)));
                        data.Byte(unchecked((byte)units));
                    }
                    else throw Errors.Create(ErrorCode.Unwind);
                    return;
                default: throw Errors.Create(ErrorCode.Unwind);
            }
        }

    }
}
