namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal interface ICodeBuffer
    {
        int Length { get; }
        ReadOnlySpan<byte> WrittenSpan { get; }
        void WriteByte(byte value);
        void WriteUInt16(ushort value);
        void WriteUInt32(uint value);
        void WriteUInt64(ulong value);
        void Append(ReadOnlySpan<byte> bytes);
        void PatchUInt32(int offset, uint value);
        byte[] ToArray();
    }
}
