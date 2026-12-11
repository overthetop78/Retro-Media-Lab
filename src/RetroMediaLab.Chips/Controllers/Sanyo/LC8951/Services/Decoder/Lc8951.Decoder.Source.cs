using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private interface IDecoderSectorSource
    {
        void Read(Span<byte> destination, Span<byte> subheader);
    }

    private readonly struct BusSectorSource(ILc8951Bus bus) : IDecoderSectorSource
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Read(Span<byte> destination, Span<byte> subheader) => bus.ReadSector(destination, subheader);
    }

    private readonly struct SerialSectorSource(SerialState serial) : IDecoderSectorSource
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Read(Span<byte> destination, Span<byte> subheader) => ReadSerialSector(serial, destination, subheader);
    }
}
