using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private static void cdd_read_data<TSource>(
        TSource source,
        Span<byte> destination,
        Span<byte> subheader)
        where TSource : struct, IDecoderSectorSource
    {
        source.Read(destination, subheader);
    }

    private void cdc_decoder_update<TSource>(
        uint header,
        TSource source)
        where TSource : struct, IDecoderSectorSource
    {
        unchecked
        {
            byte control0 = cdc.ctrl[Control0Index];

            if ((control0 & Control0Decode) == 0)
                return;

            int cycle = sub_cycles;

            byte previousIrq = cdc.irq;

            if (cycle > cdc.cycles[IrqCycleIndex])
                previousIrq &= DecoderInterruptClear;

            MemoryMarshal.Write(
                cdc.head.AsSpan(0, SectorHeaderSize),
                in header);

            cdc.stat[StatusValidationIndex] = 0;
            cdc.ifstat &= DecoderInterruptClear;

            cdc.cycles[IrqCycleIndex] =
                cycle + _decoderInterruptDelay;

            if ((cdc.ifctrl & DecoderInterrupt) != 0)
            {
                if (previousIrq == 0)
                    _bus.RequestInterrupt();

                cdc.irq = (byte)(
                    previousIrq | DecoderInterrupt);
            }

            control0 = cdc.ctrl[Control0Index];

            if ((control0 & Control0BufferWrite) == 0)
                return;

            cdc.pt.Word += RawSectorSize;
            cdc.wa.Word += RawSectorSize;

            int offset =
                cdc.pt.Word & BufferAddressMask;

            Span<byte> ram = cdc.ram;

            MemoryMarshal.Write(
                ram.Slice(offset, SectorHeaderSize),
                in header);

            offset += SectorHeaderSize;

            if (cdc.head[SectorHeaderSize - 1] == SectorMode1)
            {
                cdd_read_data(
                    source,
                    ram.Slice(offset, XaDataAndParitySize),
                    Span<byte>.Empty);

                offset += Mode1DataSize;
            }
            else
            {
                byte control1 = cdc.ctrl[Control1Index];

                Span<byte> subheader = cdc.head.AsSpan(
                    XaHeaderIndex * SectorHeaderSize,
                    SectorHeaderSize);

                if ((control1 & Control1Mode2) != 0)
                {
                    cdd_read_data(
                        source,
                        ram.Slice(
                            offset + XaSubheaderSize,
                            XaDataAndParitySize),
                        subheader);

                    subheader.CopyTo(
                        ram.Slice(offset, SectorHeaderSize));

                    subheader.CopyTo(
                        ram.Slice(
                            offset + SectorHeaderSize,
                            SectorHeaderSize));

                    offset += RawSectorSize - Mode1DataOffset;
                }
                else
                {
                    cdd_read_data(
                        source,
                        ram.Slice(offset, XaDataAndParitySize),
                        subheader);

                    offset += XaDataAndParitySize;
                }

                if ((cdc.ctrl[Control0Index] & Control0FormFromSubheader) != 0)
                {
                    cdc.stat[StatusModeIndex] = (byte)(
                        (cdc.ctrl[Control1Index] & Control1Mode2) |
                        ((subheader[XaSubmodeByte] &
                          XaSubmodeForm2) >> XaFormStatusShift));
                }
            }

            if (offset > BufferCapacity)
            {
                ram.Slice(
                    BufferCapacity,
                    offset - BufferCapacity)
                    .CopyTo(ram);
            }
        }
    }
}
