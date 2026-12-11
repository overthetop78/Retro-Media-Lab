using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private interface IDecoderSectorSource
    {
        void Read(Span<byte> destination, Span<byte> subheader);
        bool ReadRaw(Memory<byte> destination, Span<byte> errors);
        byte WordStatus0 { get; }
        byte WordStatus3 { get; }
    }

    private readonly struct BusSectorSource(ILc8951Bus bus) : IDecoderSectorSource
    {
        public byte WordStatus0 => 0;
        public byte WordStatus3 => 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Read(Span<byte> destination, Span<byte> subheader) => bus.ReadSector(destination, subheader);

        public bool ReadRaw(Memory<byte> destination, Span<byte> errors)
        {
            errors.Clear();
            return bus.ReadRawSector(destination);
        }
    }

    private readonly struct SerialSectorSource(SerialState serial) : IDecoderSectorSource
    {
        public byte WordStatus0 => serial.WordStatus0;
        public byte WordStatus3 => serial.WordStatus3;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Read(Span<byte> destination, Span<byte> subheader) => ReadSerialSector(serial, destination, subheader);

        public bool ReadRaw(Memory<byte> destination, Span<byte> errors)
        {
            serial.Frame.AsSpan().CopyTo(destination.Span);
            serial.Errors.AsSpan().CopyTo(errors);
            return true;
        }
    }
}
