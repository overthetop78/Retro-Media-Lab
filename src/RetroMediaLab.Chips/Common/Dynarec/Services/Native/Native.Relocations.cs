using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Native
{
    internal static class Relocations
    {
        internal static void Apply(Span<byte> image, nuint executionAddress,
            ReadOnlySpan<Relocation> relocations)
        {
            foreach (Relocation relocation in relocations)
            {
                Int128 target = relocation.IsExternal ? (Int128)relocation.ExternalTarget
                    : (Int128)executionAddress + relocation.TargetOffset;
                if (!relocation.IsExternal &&
                    (relocation.TargetOffset < 0 || relocation.TargetOffset > image.Length)) Reject();
                target += relocation.Addend;
                if (target < 0 || target > ulong.MaxValue) Reject();
                Int128 site = (Int128)executionAddress + relocation.Offset;
                switch (relocation.Kind)
                {
                    case RelocationKind.Absolute32:
                        if (target > uint.MaxValue) Reject();
                        BinaryPrimitives.WriteUInt32LittleEndian(Range(image, relocation.Offset, sizeof(uint)), (uint)target);
                        break;
                    case RelocationKind.Absolute64:
                        BinaryPrimitives.WriteUInt64LittleEndian(Range(image, relocation.Offset, sizeof(ulong)), (ulong)target);
                        break;
                    case RelocationKind.Relative32:
                        Int128 relative = target - (site + sizeof(uint));
                        if (relative < int.MinValue || relative > int.MaxValue) Reject();
                        BinaryPrimitives.WriteInt32LittleEndian(Range(image, relocation.Offset, sizeof(uint)), (int)relative);
                        break;
                    case RelocationKind.Relative32X86:
                        if (target > uint.MaxValue || site + sizeof(uint) > (Int128)uint.MaxValue + 1) Reject();
                        uint wrapped = unchecked((uint)target - (uint)(site + sizeof(uint)));
                        BinaryPrimitives.WriteUInt32LittleEndian(Range(image, relocation.Offset, sizeof(uint)), wrapped);
                        break;
                    case RelocationKind.Arm64Branch26:
                        ArmAligned(relocation.Offset);
                        Span<byte> branch = Range(image, relocation.Offset, sizeof(uint));
                        Int128 displacement = target - site;
                        if ((displacement & 3) != 0) Reject();
                        Int128 words = displacement >> 2;
                        if (words < -(((Int128)1) << (RelocationConstants.BranchBits - 1)) ||
                            words >= (((Int128)1) << (RelocationConstants.BranchBits - 1))) Reject();
                        uint word = BinaryPrimitives.ReadUInt32LittleEndian(branch);
                        BinaryPrimitives.WriteUInt32LittleEndian(branch,
                            (word & ~RelocationConstants.BranchMask) |
                            (unchecked((uint)(int)words) & RelocationConstants.BranchMask));
                        break;
                    case RelocationKind.Arm64PageAddress:
                        ArmAligned(relocation.Offset);
                        Span<byte> pair = Range(image, relocation.Offset, 2 * sizeof(uint));
                        Int128 pages = (target >> RelocationConstants.ArmPageShift)
                            - (site >> RelocationConstants.ArmPageShift);
                        if (pages < -(((Int128)1) << (RelocationConstants.ArmPageImmediateBits - 1)) ||
                            pages >= (((Int128)1) << (RelocationConstants.ArmPageImmediateBits - 1))) Reject();
                        uint immediate = unchecked((uint)(int)pages);
                        uint adrp = BinaryPrimitives.ReadUInt32LittleEndian(pair);
                        uint add = BinaryPrimitives.ReadUInt32LittleEndian(pair.Slice(sizeof(uint)));
                        adrp = (adrp & ~RelocationConstants.ArmPageImmediateMask)
                            | ((immediate & 3) << 29) | (((immediate >> 2) & 0x7ffff) << 5);
                        add = (add & ~RelocationConstants.ArmAddImmediateMask)
                            | ((uint)((ulong)target & RelocationConstants.ArmPageMask) << 10);
                        BinaryPrimitives.WriteUInt32LittleEndian(pair, adrp);
                        BinaryPrimitives.WriteUInt32LittleEndian(pair.Slice(sizeof(uint)), add);
                        break;
                    case RelocationKind.Arm64Move64:
                        ArmAligned(relocation.Offset);
                        Span<byte> moves = Range(image, relocation.Offset,
                            RelocationConstants.ArmMoveChunks * sizeof(uint));
                        for (int i = 0; i < RelocationConstants.ArmMoveChunks; i++)
                        {
                            Span<byte> instruction = moves.Slice(i * sizeof(uint), sizeof(uint));
                            uint encoded = BinaryPrimitives.ReadUInt32LittleEndian(instruction);
                            uint part = (uint)(((ulong)target >> (i * RelocationConstants.ArmMoveChunkBits)) & ushort.MaxValue);
                            BinaryPrimitives.WriteUInt32LittleEndian(instruction,
                                (encoded & ~RelocationConstants.ArmMoveImmediateMask) | (part << 5));
                        }
                        break;
                    default:
                        Reject();
                        break;
                }
            }
        }

        private static Span<byte> Range(Span<byte> image, int offset, int bytes)
        {
            if (offset < 0 || bytes > image.Length || offset > image.Length - bytes) Reject();
            return image.Slice(offset, bytes);
        }
        private static void ArmAligned(int offset)
        {
            if ((offset & (RelocationConstants.ArmWordBytes - 1)) != 0) Reject();
        }
        private static void Reject() => throw new ArgumentException(MappingErrors.Relocation);
    }
}
