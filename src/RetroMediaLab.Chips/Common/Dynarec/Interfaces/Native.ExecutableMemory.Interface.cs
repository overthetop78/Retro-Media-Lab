namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal interface IExecutableMemory : IDisposable
    {
        nint Address { get; }
        int Length { get; }
        bool IsExecutable { get; }
        void Write(int offset, ReadOnlySpan<byte> bytes);
        void Publish();
    }
}
