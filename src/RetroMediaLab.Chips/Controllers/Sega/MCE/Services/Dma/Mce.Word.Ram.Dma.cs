using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;

public sealed partial class MceGraphics
{
    private void word_ram_0_dma_w(uint length)
    {
        TransferWordRam(
            length,
            _bus.WordRam[0].Span[..0x20000]);
    }

    private void word_ram_1_dma_w(uint length)
    {
        TransferWordRam(
            length,
            _bus.WordRam[1].Span[..0x20000]);
    }

    private void word_ram_2M_dma_w(uint length)
    {
        TransferWordRam(
            length,
            word_ram_2M.AsSpan(0, 0x40000));
    }

    private void TransferWordRam(
        uint length,
        Span<byte> destination)
    {
        unchecked
        {
            uint words = length >> 1;
            uint remaining = words << 1;

            int sourceOffset =
                cdc_dac.Word & 0x3FFE;

            int destinationMask =
                destination.Length - 1;

            int destinationOffset =
                (scd_regs[0x0A >> 1].Word << 3)
                & (destinationMask & ~1);

            scd_regs[0x0A >> 1].Word +=
                (ushort)(words >> 2);

            cdc_dac.Word +=
                (ushort)remaining;

            ReadOnlySpan<byte> source =
                _bus.CdcRam.Span[..0x4000];

            while (remaining != 0)
            {
                int count = (int)Math.Min(
                    remaining,
                    (uint)Math.Min(
                        source.Length - sourceOffset,
                        destination.Length - destinationOffset));

                ReadOnlySpan<byte> input =
                    source.Slice(sourceOffset, count);

                Span<byte> output =
                    destination.Slice(destinationOffset, count);

                if (BitConverter.IsLittleEndian)
                {
                    BinaryPrimitives.ReverseEndianness(
                        MemoryMarshal.Cast<byte, ushort>(input),
                        MemoryMarshal.Cast<byte, ushort>(output));
                }
                else
                {
                    input.CopyTo(output);
                }

                remaining -= (uint)count;

                sourceOffset =
                    (sourceOffset + count) & 0x3FFF;

                destinationOffset =
                    (destinationOffset + count) &
                    destinationMask;
            }
        }
    }
    public void DmaWordRam0(uint length) => word_ram_0_dma_w(length);
    public void DmaWordRam1(uint length) => word_ram_1_dma_w(length);
    public void DmaWordRam2M(uint length) => word_ram_2M_dma_w(length);
}
