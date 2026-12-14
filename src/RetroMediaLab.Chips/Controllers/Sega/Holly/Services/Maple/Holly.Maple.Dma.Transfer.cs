using System.Buffers.Binary;
using System.Diagnostics;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.HollyInterruptId;
using static RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public sealed unsafe partial class HollyMapleDma
{
    private readonly uint[] InputBuffer = new uint[InputFrameBytes / sizeof(uint)];

    private void DoDma()
    {
        _holly.Host.Verify((_holly.SB_MDEN & 1) != 0);
        _holly.Host.Verify((_holly.SB_MDST & 1) != 0);

#if HOLLY_DMA_TRACE
        Debug.WriteLine($"{HollyDiagnostics.MapleDoMapleDmaSBMDSTAR}{_holly.SB_MDSTAR:x}");
#endif
        uint address = _holly.SB_MDSTAR;


        _holly.Maple.PrepareTransfer();

        bool swapMsb = _holly.SB_MMSEL == 0;
        ulong transferOut = 0;
        ulong transferIn = 0;
        uint firstAddress = address;
        uint ramSize = _holly.Host.RamSize;
        bool last = false;
        uint* output = stackalloc uint[DmaOutputWordCount];
        while (!last)
        {
            if ((address >> 26) != 3 || address > HollyBusConstants.DmaRamAreaEndUnsigned - sizeof(uint)
                || address - firstAddress > ramSize || ramSize - (address - firstAddress) < sizeof(uint))
            {
                AbortDma();
                return;
            }
            uint header1 = _holly.Host.Read32WithoutMmu(address);
            uint header2 = 0;

            last = (header1 >> 31) == 1;
            uint payloadLength = (header1 & HollyBusConstants.ByteMask) + 1;
            var operation = (MaplePattern)((header1 >> 8) & 7);
            uint bus = (header1 >> 16) & 3;
            if (operation == MaplePattern.Start)
            {
                uint descriptorSize = (DescriptorHeaderWords + payloadLength) * sizeof(uint);
                if (descriptorSize > HollyBusConstants.DmaRamAreaEndUnsigned - address
                    || descriptorSize > ramSize - (address - firstAddress))
                {
                    AbortDma();
                    return;
                }
                header2 = _holly.Host.Read32WithoutMmu(address + sizeof(uint))
                    & HollyBusConstants.PhysicalBurstAddressMask;
            }

            switch (operation)
            {
                case MaplePattern.Start:
                {
#if STRICT_MODE
                    if (!CheckMdapro(header2))
                    {
#else
                    if (_holly.Host.GetMemoryPointer(header2, 1) == null)
                    {
                        Trace.TraceInformation($"{HollyDiagnostics.DMAErrorDestinationNotInSystemRam}{header2:x}");
#endif
                        header2 = 0;
                    }

                    uint* data = (uint*)_holly.Host.GetMemoryPointer(address + 8, payloadLength * sizeof(uint));
                    if (data == null && (_holly.Host.GetMemoryPointer(address + 8, 1) == null
                        || payloadLength * sizeof(uint) > HollyBusConstants.DmaRamAreaEndUnsigned - (address + 8)))
                    {
                        Trace.TraceWarning($"{HollyDiagnostics.MAPLEERRORINVALIDSBMDSTARValue0x}{address:X}");
                        _holly.SB_MDST = 0;
                        ClearDmaReplies();
                        return;
                    }
                    uint rawHeader = data != null ? data[0] : _holly.Host.Read32WithoutMmu(address + 8);
                    uint frameHeader = swapMsb ? BinaryPrimitives.ReverseEndianness(rawHeader) : rawHeader;
                    uint command = frameHeader & HollyBusConstants.ByteMask;
                    uint recipient = (frameHeader >> 8) & HollyBusConstants.ByteMask;

                    IHollyMapleDevice? device = _holly.Maple.ResolveDevice(bus, recipient, out uint port);

                    if (device is not null)
                    {
                        uint outputLength;
                        fixed (uint* input = InputBuffer)
                        {
                            if (swapMsb || data == null)
                            {
                                for (uint i = 0; i < payloadLength; i++)
                                {
                                    uint value = data != null ? data[i]
                                        : _holly.Host.Read32WithoutMmu(address + 8 + i * sizeof(uint));
                                    input[i] = swapMsb ? BinaryPrimitives.ReverseEndianness(value) : value;
                                }
                                data = input;
                            }
                            outputLength = device.RawDma(data, payloadLength * sizeof(uint), output);

                            if (outputLength > DmaOutputWordCount * sizeof(uint)
                                || (outputLength & (sizeof(uint) - 1)) != 0)
                            {
                                AbortDma(MapleOverrun);
                                return;
                            }
                        }
                        transferIn += payloadLength * sizeof(uint) + 3;
                        transferOut += outputLength + 3;
#if STRICT_MODE
                        if (outputLength != 0
                            && !CheckMdapro(unchecked(header2 + outputLength - 1)))
                        {
                            _holly.Interrupts.RaiseInterrupt(MapleOverrun);
                            _holly.SB_MDST = 0;
                            ClearDmaReplies();
                            return;
                        }
#endif
                        if (swapMsb)
                            for (uint i = 0; i < outputLength / 4; i++)
                                output[i] = BinaryPrimitives.ReverseEndianness(output[i]);
                        int wordCount = checked((int)(outputLength / sizeof(uint)));
                        new ReadOnlySpan<uint>(output, wordCount).CopyTo(ReserveDmaReply(header2, wordCount));
                    }
                    else
                    {
                        if (port != 5 && command != 1)
                            Trace.TraceInformation($"{HollyDiagnostics.MAPLEUnknownDeviceBus}{bus}{HollyDiagnostics.Port}{port}{HollyDiagnostics.Cmd}{command}{HollyDiagnostics.Reci}{recipient}");
                        ReserveDmaReply(header2, 1)[0] = uint.MaxValue;
                    }

                    address += (2 + payloadLength) * sizeof(uint);
                    break;
                }

                case MaplePattern.SdckbOccupy:
                {
                    IHollyMapleDevice? device = _holly.Maple.GetMainDevice((header1 >> 16) & 3);
                    if (device is not null)
                    {
                        SdckbOccupied = SdckbOccupied || device.GetLightGunPosition();
                        transferIn++;
                    }
                    address += sizeof(uint);
                    break;
                }

                case MaplePattern.SdckbOccupyCancel:
                    SdckbOccupied = false;
                    address += sizeof(uint);
                    break;

                case MaplePattern.Reset:
                    address += sizeof(uint);
                    transferIn++;
                    break;

                case MaplePattern.Nop:
                    address += sizeof(uint);
                    break;

                default:
                    Trace.TraceInformation($"{HollyDiagnostics.MAPLEUnknownMapleOp}{(uint)operation}{HollyDiagnostics.Length}{payloadLength * 4}");
                    address += sizeof(uint);
                    break;
            }
        }

        if (!SdckbOccupied)
        {
            ulong frequency = _holly.Host.Frequency;
            ulong cycles = frequency * Math.Min(transferIn, InputBytesPerSecond) / InputBytesPerSecond
                + frequency * Math.Min(transferOut, OutputBytesPerSecond) / OutputBytesPerSecond;
            _holly.Host.Request(_schedulerId, checked((int)Math.Min(cycles, frequency)));
        }
    }

    private void AbortDma(HollyInterruptId error = MapleInvalidAddress)
    {
        if (_schedulerId >= 0) _holly.Host.Request(_schedulerId, -1);
        _holly.SB_MDST = 0;
        SdckbOccupied = false;
        ClearDmaReplies();
        _holly.Interrupts.RaiseInterrupt(error);
    }

}
