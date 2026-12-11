namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private interface IDecoderSectorSource
    {
        bool ReadRaw(Memory<byte> destination, Span<byte> errors);
        byte WordStatus0 { get; }
        byte WordStatus3 { get; }
    }

    private readonly struct BusSectorSource(ILc8951Bus bus) : IDecoderSectorSource
    {
        public byte WordStatus0 => 0;
        public byte WordStatus3 => 0;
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
        public bool ReadRaw(Memory<byte> destination, Span<byte> errors)
        {
            serial.Frame.AsSpan().CopyTo(destination.Span);
            serial.Errors.AsSpan().CopyTo(errors);
            return true;
        }
    }
}
