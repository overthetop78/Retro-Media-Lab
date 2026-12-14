using System.Diagnostics;
using System.IO;
using System.IO.Hashing;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract unsafe partial class MapleBaseMie
{
    protected void Reply(byte code, byte sizeWords = 0)
    {
        W32(
            (uint)code
            | JvsReplyOrigin
            | ((uint)sizeWords << MapleFrameConstants.SizeShift));
    }

    public override uint RawDma(
        uint* input,
        uint inputLength,
        uint* output)
    {
        if (output == null)
            throw new ArgumentNullException(nameof(output));

        if (input == null || !IsValidFrameLength(inputLength))
            return WriteNoResponse(output);

        uint header = input[0];
        uint command = header & MapleFrameConstants.ByteMask;
        uint recipient = (header >> MapleFrameConstants.SenderShift) & MapleFrameConstants.ByteMask;
        uint sender = (header >> MapleFrameConstants.RecipientShift) & MapleFrameConstants.ByteMask;

        uint payloadLength = (header >> MapleFrameConstants.SizeShift) * sizeof(uint);

        if (payloadLength > inputLength - sizeof(uint))
            return WriteFrameError(output, sender, recipient);

        MapleMessage message = default;

        new ReadOnlySpan<byte>(
            input, (int)inputLength).CopyTo(
                new Span<byte>(&message, (int)inputLength));

        uint outputLength = 0;

        InMessage = &message;

        DmaBufferOut = (byte*)output + sizeof(uint);
        DmaBufferOutEnd = (byte*)output + MaximumFrameBytes;
        DmaCountOut = &outputLength;

        DmaBufferIn = (byte*)input + sizeof(uint);
        DmaCountIn = payloadLength;

        try
        {
#if DUMP_JVS
            Console.Write(MapleFrameDiagnostics.JVSINFormat);
            foreach (byte value in new ReadOnlySpan<byte>(
                input, (int)inputLength))
            {
                Console.Write($"{value:x2}{MapleFrameDiagnostics.HexByteFormatPart0}");
            }
            Console.WriteLine();
#endif

            uint response = Dma(command);

            if (response != MDRE_UnknownCmd)
            {
                if (outputLength > MaximumPayloadBytes
                    || (outputLength & MapleFrameConstants.WordAlignmentMask) != 0)
                {
                    return WriteFrameError(
                        output, sender, recipient);
                }

                output[0] =
                    response
                    | (sender << MapleFrameConstants.SenderShift)
                    | (recipient << MapleFrameConstants.RecipientShift)
                    | ((outputLength / sizeof(uint)) << MapleFrameConstants.SizeShift);

                return outputLength + sizeof(uint);
            }

            DmaBufferOut = (byte*)output;
            outputLength = 0;

            switch (command)
            {
                case MDC_JVSCommand:
                    Handle86Subcommand();
                    break;

                case MDC_JVSUploadFirmware:
                    UploadFirmware();
                    break;

                case MDC_JVSGetId:
                    Debug.WriteLine(
                        $"{MapleFrameDiagnostics.BusJVSGetIdFormatPart0}{BusId}{MapleFrameDiagnostics.BusJVSGetIdFormatPart1}");

                    Reply((byte)MDRS_JVSGetIdReply, 7);
                    WBytes(JvsId.AsSpan(0, IdentityFirstLength));

                    Reply((byte)MDRS_JVSGetIdReply, 5);
                    WBytes(JvsId.AsSpan(IdentityFirstLength, IdentitySecondLength));
                    break;

                default:
                    Debug.WriteLine(
                        $"{MapleFrameDiagnostics.BaseMIEUnknownMapleCommandFormatPart0}{command:x}");

                    Reply((byte)MDRE_UnknownCmd);
                    break;
            }

            if (outputLength > MaximumFrameBytes
                || (outputLength & MapleFrameConstants.WordAlignmentMask) != 0)
            {
                return WriteFrameError(
                    output, sender, recipient);
            }

#if DUMP_JVS
            Console.Write(MapleFrameDiagnostics.JVSOUTFormat);
            foreach (byte value in new ReadOnlySpan<byte>(
                output, (int)outputLength))
            {
                Console.Write($"{value:x2}{MapleFrameDiagnostics.HexByteFormatPart0}");
            }
            Console.WriteLine();
#endif

            return outputLength;
        }
        catch (MapleFrameException)
        {
            return WriteFrameError(
                output, sender, recipient);
        }
        finally
        {
            InMessage = null;
            DmaBufferOut = null;
            DmaBufferOutEnd = null;
            DmaCountOut = null;
            DmaBufferIn = null;
            DmaCountIn = 0;
        }
    }

    private void UploadFirmware()
    {
        EnsureReadable(2);

        if (DmaBufferIn[1] == 0xff)
        {
            _firmwareRam ??= new byte[FirmwareCapacity];

            uint hash = XxHash32.HashToUInt32(_firmwareRam);

            Debug.WriteLine(
                $"{MapleFrameDiagnostics.JVSFirmwareHashFormatPart0}{hash:x8}");

            FirmwareLoaded(hash);

#if DUMP_JVS_FW
            for (int i = 0; ; i++)
            {
                string filename = $"{MapleFrameDiagnostics.ZfwbinFormatPart0}{i}{MapleFrameDiagnostics.ZfwbinFormatPart1}";

                if (!File.Exists(filename))
                {
                    Debug.WriteLine(
                        $"{MapleFrameDiagnostics.SavingJVSFirmwareToFormatPart0}{filename}");

                    using var stream = File.Create(filename);

                    foreach (byte value in _firmwareRam)
                    {
                        if (OperatingSystem.IsWindows()
                            && value == (byte)'\n')
                        {
                            stream.WriteByte((byte)'\r');
                        }

                        stream.WriteByte(value);
                    }

                    break;
                }
            }
#endif

            _firmwareRam = null;

            Reply((byte)MDRS_DeviceReply);
            return;
        }

        EnsureReadable(FirmwareRequestHeaderLength);

        int bytes =
            DmaBufferIn[0] == 0xff ? LongFirmwareChunkLength : ShortFirmwareChunkLength;

        EnsureReadable((uint)(FirmwareRequestHeaderLength + bytes));

        int address =
            (DmaBufferIn[FirmwareAddressHighOffset] << MapleFrameConstants.SenderShift) | DmaBufferIn[FirmwareAddressLowOffset];

        if (address > FirmwareCapacity - bytes)
        {
            throw new MapleFrameException(
                MapleFrameDiagnostics.InvalidMIEFirmwareAddress);
        }

        _firmwareRam ??= new byte[FirmwareCapacity];

        new ReadOnlySpan<byte>(
            DmaBufferIn + FirmwareRequestHeaderLength, bytes).CopyTo(
                _firmwareRam.AsSpan(address, bytes));

        byte sum = 0;

        for (int i = 0; i < LongFirmwareChunkLength; i++)
            sum = unchecked((byte)(sum + DmaBufferIn[i]));

        Reply((byte)MDC_JVSUploadFirmware, 1);
        W32(sum);
        Reply((byte)MDRS_DeviceReply);
    }

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_JVSSelfTest:
                W32(0);
                return MDRS_JVSSelfTestReply;

            case MDC_DeviceRequest:
                return MDRS_DeviceStatus;

            case MDC_AllStatusReq:
                return MDRS_DeviceStatusAll;

            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;

            default:
                return MDRE_UnknownCmd;
        }
    }
}
