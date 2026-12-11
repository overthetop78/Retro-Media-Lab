using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
public sealed partial class Lc8951
{
    private static void cdd_read_data<TSource>(TSource source, ArrayPointer<byte> destination, ArrayPointer<byte> subheader) where TSource : struct, IDecoderSectorSource
        => source.Read(destination.Bytes(XaDataAndParitySize), subheader.IsNull ? [] : subheader.Bytes(SectorHeaderSize));
    private void cdc_decoder_update<TSource>(uint header, TSource source) where TSource : struct, IDecoderSectorSource
    {
        unchecked
        {
            if (((unchecked((int)(cdc.ctrl[Control0Index])) & Control0Decode) != 0))
            {
                int cycle = sub_cycles;
                byte previousIrq = cdc.irq;
                if (cycle > cdc.cycles[IrqCycleIndex]) previousIrq &= DecoderInterruptClear;
                new ArrayPointer<byte>(cdc.head, CurrentHeaderIndex * SectorHeaderSize).Cast<uint>()[0] = header;
                cdc.stat[StatusValidationIndex] = unchecked((byte)(0));
                cdc.ifstat &= unchecked((byte)((~DecoderInterrupt)));
                cdc.cycles[IrqCycleIndex] = (cycle + _decoderInterruptDelay);
                if (((unchecked((int)(cdc.ifctrl)) & DecoderInterrupt) != 0))
                {
                    if (previousIrq == 0)
                        _bus.RequestInterrupt();

                    cdc.irq = (byte)(previousIrq | DecoderInterrupt);
                }

                if (((unchecked((int)(cdc.ctrl[Control0Index])) & Control0BufferWrite) != 0))
                {
                    int offset = default;
                    cdc.pt.Word += unchecked((ushort)(RawSectorSize));
                    cdc.wa.Word += unchecked((ushort)(RawSectorSize));
                    offset = (unchecked((int)(cdc.pt.Word)) & BufferAddressMask);
                    (new ArrayPointer<byte>(cdc.ram) + offset).Cast<uint>()[0] = header;
                    offset += SectorHeaderSize;
                    if ((unchecked((int)(new ArrayPointer<byte>(cdc.head, CurrentHeaderIndex * SectorHeaderSize)[(int)(3)])) == 1))
                    {
                        cdd_read_data(source, (new ArrayPointer<byte>(cdc.ram) + offset), default(ArrayPointer<byte>));
                        offset += Mode1DataSize;
                    }
                    else
                    {
                        if (((unchecked((int)(cdc.ctrl[Control1Index])) & Control1Mode2) != 0))
                        {
                            cdd_read_data(source, ((new ArrayPointer<byte>(cdc.ram) + offset) + XaSubheaderSize), new ArrayPointer<byte>(cdc.head, XaHeaderIndex * SectorHeaderSize));
                            (new ArrayPointer<byte>(cdc.ram) + offset).Cast<uint>()[0] = new ArrayPointer<byte>(cdc.head, XaHeaderIndex * SectorHeaderSize).Cast<uint>()[0];
                            ((new ArrayPointer<byte>(cdc.ram) + offset) + 4).Cast<uint>()[0] = new ArrayPointer<byte>(cdc.head, XaHeaderIndex * SectorHeaderSize).Cast<uint>()[0];
                            offset += (RawSectorSize - Mode1DataOffset);
                        }
                        else
                        {
                            cdd_read_data(source, (new ArrayPointer<byte>(cdc.ram) + offset), new ArrayPointer<byte>(cdc.head, XaHeaderIndex * SectorHeaderSize));
                            offset += XaDataAndParitySize;
                        }

                        if (((unchecked((int)(cdc.ctrl[Control0Index])) & Control0FormFromSubheader) != 0))
                        {
                            cdc.stat[StatusModeIndex] = unchecked((byte)(((unchecked((int)(cdc.ctrl[Control1Index])) & Control1Mode2) | ((unchecked((int)(new ArrayPointer<byte>(cdc.head, XaHeaderIndex * SectorHeaderSize)[(int)(2)])) & XaSubmodeForm2) >> XaFormStatusShift))));
                        }
                    }

                    if ((offset > BufferCapacity))
                    {
                        CopyMemory(new ArrayPointer<byte>(cdc.ram), (new ArrayPointer<byte>(cdc.ram) + BufferCapacity), (offset - BufferCapacity));
                    }
                }
            }
        }
    }
}
