using System.Runtime.CompilerServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public abstract unsafe partial class MapleBase
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static bool IsValidFrameLength(uint length)
    {
        return length >= sizeof(uint)
            && length <= MaximumFrameBytes
            && (length & MapleFrameConstants.WordAlignmentMask) == 0;
    }

    protected uint Dma(
        uint command,
        uint* input,
        uint inputLength,
        uint* output,
        ref uint outputLength)
    {
        fixed (uint* count = &outputLength)
        {
            DmaBufferOut = (byte*)output;

            DmaBufferOutEnd =
                DmaBufferOut + MaximumPayloadBytes;

            DmaCountOut = count;

            DmaBufferIn = (byte*)input;
            DmaCountIn = inputLength;

            try
            {
                return Dma(command);
            }
            finally
            {
                DmaBufferOut = null;
                DmaBufferOutEnd = null;
                DmaCountOut = null;
                DmaBufferIn = null;
                DmaCountIn = 0;
            }
        }
    }

    protected abstract uint Dma(uint command);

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

        uint outputLength = 0;

        MapleMessage message = default;
        new ReadOnlySpan<byte>(input, (int)inputLength).CopyTo(new Span<byte>(&message, (int)inputLength));
        if (message.GetDataSize() > inputLength - sizeof(uint))
            return WriteFrameError(output, sender, recipient);
        InMessage = &message;

        try
        {
            uint response = Dma(
                command,
                input + 1,
                message.GetDataSize(),
                output + 1,
                ref outputLength);

            if (outputLength > MaximumPayloadBytes
                || (outputLength & MapleFrameConstants.WordAlignmentMask) != 0)
            {
                return WriteFrameError(
                    output, sender, recipient);
            }

            if ((recipient & MapleFrameConstants.MainPortBit) != 0)
                recipient |= Bus.GetAttachedDevices(BusId);

            output[0] =
                response
                | (sender << MapleFrameConstants.SenderShift)
                | (recipient << MapleFrameConstants.RecipientShift)
                | ((outputLength / sizeof(uint)) << MapleFrameConstants.SizeShift);

            return outputLength + sizeof(uint);
        }
        catch (MapleFrameException)
        {
            return WriteFrameError(
                output, sender, recipient);
        }
        finally
        {
            InMessage = null;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static uint WriteNoResponse(uint* output)
    {
        output[0] = uint.MaxValue;
        return sizeof(uint);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected static uint WriteFrameError(
        uint* output,
        uint sender,
        uint recipient)
    {
        output[0] =
            (uint)MapleProtocol.MDRE_TransmitAgain
            | (sender << MapleFrameConstants.SenderShift)
            | (recipient << MapleFrameConstants.RecipientShift);

        return sizeof(uint);
    }
}
