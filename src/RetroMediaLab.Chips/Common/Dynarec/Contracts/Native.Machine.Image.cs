namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal enum CodeShape : byte { Entry, Body }
    internal enum FrameActionKind : byte
    {
        PushGeneral, PopGeneral, AllocateStack, ReleaseStack,
        SaveGeneral, RestoreGeneral, SaveVector, RestoreVector, SetFramePointer
    }
    internal readonly record struct FrameAction(
        int CodeOffset, FrameActionKind Kind, int Register, int Bytes, int CfaOffset);
    internal sealed record UnwindDefinition(
        EntryLayout Layout, CodeShape Shape, int CodeBytes, int PrologBytes,
        FrameAction[] Actions)
    {
        internal void Validate()
        {
            if (CodeBytes <= 0 || PrologBytes < 0 || PrologBytes > CodeBytes)
                throw new ArgumentException(MappingErrors.Unwind);
            int previous = 0;
            foreach (FrameAction action in Actions)
            {
                if (action.CodeOffset < previous || action.CodeOffset > CodeBytes || action.Bytes < 0)
                    throw new ArgumentException(MappingErrors.Unwind);
                previous = action.CodeOffset;
            }
            if (Shape == CodeShape.Body && (PrologBytes != 0 || Actions.Length != 0))
                throw new ArgumentException(MappingErrors.Unwind);
        }
    }

    internal sealed class MachineImage
    {
        private readonly byte[] _bytes;
        private readonly Relocation[] _relocations;
        internal Target Target { get; }
        internal int EntryOffset { get; }
        internal UnwindDefinition Unwind { get; }
        internal ReadOnlySpan<byte> Bytes => _bytes;
        internal ReadOnlySpan<Relocation> Fixups => _relocations;

        internal MachineImage(Target target, ReadOnlySpan<byte> bytes, int entryOffset,
            ReadOnlySpan<Relocation> relocations, UnwindDefinition unwind)
        {
            if (bytes.IsEmpty || entryOffset != 0 || unwind.CodeBytes != bytes.Length)
                throw new ArgumentException(MappingErrors.Allocation);
            unwind.Validate();
            if (target != unwind.Layout.Target) throw new ArgumentException(MappingErrors.Unwind);
            Target = target;
            EntryOffset = entryOffset;
            Unwind = unwind with { Actions = (FrameAction[])unwind.Actions.Clone() };
            _bytes = bytes.ToArray();
            _relocations = relocations.ToArray();
        }
    }
}
