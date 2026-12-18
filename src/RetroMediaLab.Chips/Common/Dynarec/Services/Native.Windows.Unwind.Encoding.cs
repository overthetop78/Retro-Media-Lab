namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static partial class WindowsUnwindEncoding
    {
        private const byte Version = 1;
        private const int PushNonvolatile = 0;
        private const int AllocateLarge = 1;
        private const int AllocateSmall = 2;
        private const int SaveVector128 = 8;

        internal static byte[] EncodeX64(UnwindDefinition definition)
        {
            definition.Validate();
            if (definition.Layout.Target.Architecture != Architecture.X64 || definition.PrologBytes > byte.MaxValue)
                throw new ArgumentException(MappingErrors.Unwind);
            EntryLayout layout = definition.Layout;
            FrameAction[] actions = definition.Shape == CodeShape.Body
                ? BodyActions(layout) : definition.Actions.Where(a => a.CodeOffset <= definition.PrologBytes).ToArray();
            var codes = new List<ushort>();
            for (int i = actions.Length - 1; i >= 0; i--)
            {
                FrameAction action = actions[i];
                int offset = definition.Shape == CodeShape.Body ? 0 : action.CodeOffset;
                switch (action.Kind)
                {
                    case FrameActionKind.PushGeneral:
                        codes.Add(Pack(offset, PushNonvolatile, action.Register));
                        break;
                    case FrameActionKind.AllocateStack:
                        if (action.Bytes <= 128 && action.Bytes >= sizeof(ulong) && action.Bytes % sizeof(ulong) == 0)
                            codes.Add(Pack(offset, AllocateSmall, action.Bytes / sizeof(ulong) - 1));
                        else if (action.Bytes > 0 && action.Bytes % sizeof(ulong) == 0 && action.Bytes / sizeof(ulong) <= ushort.MaxValue)
                        {
                            codes.Add(Pack(offset, AllocateLarge, 0));
                            codes.Add((ushort)(action.Bytes / sizeof(ulong)));
                        }
                        else throw new ArgumentException(MappingErrors.Unwind);
                        break;
                    case FrameActionKind.SaveVector:
                        int position = layout.FrameBytes - action.CfaOffset;
                        if (position < 0 || position % 16 != 0 || position / 16 > ushort.MaxValue)
                            throw new ArgumentException(MappingErrors.Unwind);
                        codes.Add(Pack(offset, SaveVector128, action.Register));
                        codes.Add((ushort)(position / 16));
                        break;
                    default:
                        throw new ArgumentException(MappingErrors.Unwind);
                }
            }
            if (codes.Count > byte.MaxValue) throw new ArgumentException(MappingErrors.Unwind);
            var buffer = new CodeBuffer();
            buffer.WriteByte(Version);
            buffer.WriteByte((byte)definition.PrologBytes);
            buffer.WriteByte((byte)codes.Count);
            buffer.WriteByte(0);
            foreach (ushort code in codes) buffer.WriteUInt16(code);
            if ((codes.Count & 1) != 0) buffer.WriteUInt16(0);
            return buffer.ToArray();
        }

        private static ushort Pack(int offset, int operation, int info)
        {
            if ((uint)offset > byte.MaxValue || (uint)info > 15)
                throw new ArgumentException(MappingErrors.Unwind);
            return (ushort)(offset | (operation << 8) | (info << 12));
        }

        private static FrameAction[] BodyActions(EntryLayout layout)
        {
            var actions = new List<FrameAction>();
            foreach (int register in layout.GeneralRegisters)
                actions.Add(new(0, FrameActionKind.PushGeneral, register, sizeof(ulong), 0));
            if (layout.StackBytes != 0) actions.Add(new(0, FrameActionKind.AllocateStack, 0, layout.StackBytes, 0));
            foreach (SavedRegister saved in layout.Saved.Where(s => s.Vector))
                actions.Add(new(0, FrameActionKind.SaveVector, saved.Register, saved.Bytes, saved.CfaOffset));
            return actions.ToArray();
        }
    }
}
