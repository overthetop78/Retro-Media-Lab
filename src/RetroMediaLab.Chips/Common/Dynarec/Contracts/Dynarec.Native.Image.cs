using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class CompiledRegionImage
    {
        internal IrRegion Region { get; }
        internal NativeImage Image { get; }
        internal int SpillBytes { get; }
        internal CompiledRegionImage(IrRegion region, NativeImage image, int spillBytes)
            => (Region, Image, SpillBytes) = (region, image, spillBytes);
    }

    internal readonly record struct FrameAction(
        int CodeOffset, FrameActionKind Kind, int Register, int Bytes, int StackOffset,
        int OtherRegister = Limits.NoIndex);

    internal readonly record struct NativeEntry(TranslationLocation Location, int Offset);

    internal sealed class NativeImage
    {
        private readonly Func<nint, byte[]> _finish;
        private readonly NativeEntry[] _entries;
        internal ReadOnlySpan<NativeEntry> Entries => _entries;
        private readonly FrameAction[] _frame;
        private readonly FrameAction[] _epilogue;
        internal HostLayoutKey Layout { get; }
        internal int Bytes { get; }
        internal int PrologueBytes { get; }
        internal int EpilogueOffset { get; }
        internal int StackBytes { get; }
        internal ReadOnlySpan<FrameAction> Frame => _frame;
        internal ReadOnlySpan<FrameAction> Epilogue => _epilogue;

        internal NativeImage(HostLayout layout, int bytes, int prologueBytes, int epilogueOffset,
            int stackBytes, ReadOnlySpan<FrameAction> frame, Func<nint, byte[]> finish,
            ReadOnlySpan<FrameAction> epilogue = default,
            ReadOnlySpan<NativeEntry> entries = default)
        {
            Layout = layout.Key;
            Bytes = bytes;
            PrologueBytes = prologueBytes;
            EpilogueOffset = epilogueOffset;
            StackBytes = stackBytes;
            _frame = frame.ToArray();
            _epilogue = epilogue.ToArray();
            _entries = entries.ToArray();
            _finish = finish;
        }

        internal byte[] Finish(nint address) => _finish(address);
    }
}
