using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private sealed class MceGraphicsState
    {
        public uint Cycles;
        public uint CyclesPerLine;
        public uint DotMask;
        public int TracePointerOffset;
        public ArrayPointer<ushort> TracePointer { get => new ArrayPointer<byte>(_ram).Cast<ushort>() + TracePointerOffset; set => TracePointerOffset = value - new ArrayPointer<byte>(_ram).Cast<ushort>(); }

        public int MapPointerOffset;
        public ArrayPointer<ushort> MapPointer { get => new ArrayPointer<byte>(_ram).Cast<ushort>() + MapPointerOffset; set => MapPointerOffset = value - new ArrayPointer<byte>(_ram).Cast<ushort>(); }

        public byte StampShift;
        public byte MapShift;
        public ushort BufferOffset;
        public uint BufferStart;
        private readonly byte[] _ram;
        public MceGraphicsState(byte[] ram)
        {
            _ram = ram;
        }
    }
}
