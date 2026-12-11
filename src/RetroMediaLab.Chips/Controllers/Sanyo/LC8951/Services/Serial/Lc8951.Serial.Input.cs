using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    public uint SerialSectorCount => _serialState?.SectorCount ?? 0;
    public event Action<ushort, bool, bool, bool>? SerialWordReceived;

    public void ConfigureSerial(bool csel, bool lmsel)
    {
        if (csel && lmsel) throw new ChipException(ChipError.UnsupportedFormat, ComponentName, Lc8951Diagnostics.SerialFormat, UnsupportedSerialFormat);
        SerialState serial = _serialState ??= new();
        if (serial.Bits != 0 || serial.Position != 0)
            throw new ChipException(ChipError.OperationInProgress, ComponentName, Lc8951Diagnostics.SerialFormat);
        serial.Csel = csel;
        serial.Lmsel = lmsel;
    }

    public void SetSerialLines(bool bck, bool lrck, bool data, bool c2 = false)
    {
        SerialState serial = _serialState ??= new();
        // Software reentrancy policy: ignore input while a completed frame is decoded.
        if (serial.Decoding) return;
        uint generation = _signalGeneration;
        if (serial.Lrck != lrck)
        {
            ObserveSerialWordDuration(serial, sub_cycles);
            if (!serial.Lmsel && serial.Bits == SerialWordBits)
            {
                serial.Bits = 0;
                CompleteSerialWord(serial);
                if (generation != _signalGeneration) return;
            }
            serial.Lrck = lrck;
            serial.Bits = 0;
            serial.Clocks = serial.Shift = serial.ErrorShift = 0;
        }
        bool edge = serial.Bck != bck;
        serial.Bck = bck;
        serial.Data = data;
        serial.C2 = c2;
        bool rising = serial.Csel ^ BitClockInverted;
        if (!edge || bck != rising || (serial.Lmsel && serial.Bits == SerialWordBits)) return;
        if (serial.Clocks != ushort.MaxValue) serial.Clocks++;
        serial.ErrorShift = unchecked((ushort)((serial.ErrorShift << 1) | (c2 ? 1 : 0)));
        if (serial.Lmsel)
            serial.Shift |= (ushort)((data ? 1 : 0) << serial.Bits);
        else
            serial.Shift = unchecked((ushort)((serial.Shift << 1) | (data ? 1 : 0)));
        if (serial.Bits < SerialWordBits) serial.Bits++;
        if (serial.Lmsel && serial.Bits == SerialWordBits) CompleteSerialWord(serial);
    }

    private void CompleteSerialWord(SerialState serial)
    {
        uint generation = _signalGeneration;
        ushort word = serial.Shift;
        bool firstError = (serial.ErrorShift & (1 << SerialMsbErrorShift)) != 0;
        bool secondError = (serial.ErrorShift & (1 << SerialLsbErrorShift)) != 0;
        bool lowFirst = serial.Lmsel || serial.Csel;
        if (lowFirst)
        {
            ReceiveSerialByte(serial, (byte)word, firstError);
            if (generation != _signalGeneration) return;
            ReceiveSerialByte(serial, (byte)(word >> ByteBits), secondError);
        }
        else
        {
            ReceiveSerialByte(serial, (byte)(word >> ByteBits), firstError);
            if (generation != _signalGeneration) return;
            ReceiveSerialByte(serial, (byte)word, secondError);
        }
        if (generation == _signalGeneration)
            SerialWordReceived?.Invoke(word, serial.Lrck, lowFirst ? secondError : firstError, lowFirst ? firstError : secondError);
    }

    private void ReceiveSerialByte(SerialState serial, byte data, bool error)
    {
        if (serial.Decoding) return;
        byte syncControl = cdc.ctrl[Control1Index];
        bool detect = (syncControl & Control1SyncDetection) != 0;
        bool insert = (syncControl & Control1SyncInsertion) != 0;
        if (!detect && !insert)
        {
            serial.Position = serial.SyncCount = 0;
            serial.Synchronized = false;
            return;
        }
        bool sync = false;
        if (detect)
        {
            if (serial.SyncCount == 0) serial.SyncCount = data == 0 ? 1 : 0;
            else if (serial.SyncCount <= SectorSyncOnes)
                serial.SyncCount = data == SectorSyncFillByte ? serial.SyncCount + 1 : data == 0 ? 1 : 0;
            else
            {
                sync = data == 0;
                serial.SyncCount = sync ? 0 : data == 0 ? 1 : 0;
            }
        }
        if (serial.Position == 0 && !(serial.Synchronized && insert))
        {
            if (!sync)
            {
                if (insert && !detect) serial.Synchronized = true;
                else return;
            }
            else
            {
                BeginSerialFrame(serial);
                return;
            }
        }
        else if (sync && serial.Position != SectorSyncSize - 1)
        {
            // An out-of-phase external sync truncates the current input block (§12.7.2).
            uint faultGeneration = _signalGeneration;
            cdc.stat[StatusDecodeIndex] = StatusIllegalSync;
            cdc.stat[StatusValidationIndex] = 0;
            _decoder.Active = false;
            PublishDecoderInterrupt(sub_cycles, monitor: true);
            if (faultGeneration == _signalGeneration) BeginSerialFrame(serial);
            return;
        }
        if (serial.Position == 0)
        {
            Array.Clear(serial.Errors);
            serial.WordStatus0 = serial.WordStatus3 = 0;
            if (_hostState is { BufferStopPending: true } host)
            {
                cdc.ctrl[Control0Index] &= Control0BufferWriteClear;
                host.BufferStopPending = false;
            }
        }
        int position = serial.Position++;
        serial.Frame[position] = data;
        if (error) serial.Errors[position >> ByteIndexShift] |= (byte)(1 << (position & ByteBitMask));
        if (serial.Position != serial.Frame.Length) return;
        if ((cdc.ctrl[Control1Index] & Control1Descramble) != 0) DescrambleSerialSector(serial.Frame);
        serial.Decoding = true;
        uint generation = _signalGeneration;
        try
        {
            byte flags = 0;
            for (int i = 0; i < HeaderAndSubheaderBytes; i++)
                if ((serial.Errors[(SectorHeaderOffset + i) >> ByteIndexShift] & (1 << ((SectorHeaderOffset + i) & ByteBitMask))) != 0)
                    flags |= (byte)(HeaderErrorFirstBit >> i);
            cdc.stat[StatusHeaderErrorIndex] = flags;
            cdc_decoder_update(MemoryMarshal.Read<uint>(serial.Frame.AsSpan(SectorHeaderOffset, SectorHeaderSize)), new SerialSectorSource(serial));
            if (generation != _signalGeneration) return;
            serial.SectorCount++;
        }
        finally { if (generation == _signalGeneration) { serial.Decoding = false; serial.Position = serial.SyncCount = 0; } }
    }

    private void BeginSerialFrame(SerialState serial)
    {
        serial.Frame.AsSpan(0, SectorSyncSize).Fill(SectorSyncFillByte);
        serial.Frame[0] = serial.Frame[SectorSyncSize - 1] = 0;
        Array.Clear(serial.Errors);
        serial.Position = SectorSyncSize;
        serial.WordStatus0 = serial.WordStatus3 = 0;
        serial.SyncCount = 0;
        serial.Synchronized = true;
        if (_hostState is { BufferStopPending: true } host)
        {
            cdc.ctrl[Control0Index] &= Control0BufferWriteClear;
            host.BufferStopPending = false;
        }
    }

    private static bool HasSectorSync(ReadOnlySpan<byte> sector)
    {
        if (sector[0] != 0 || sector[SectorSyncSize - 1] != 0) return false;
        for (int i = 1; i <= SectorSyncOnes; i++)
            if (sector[i] != SectorSyncFillByte) return false;
        return true;
    }

    private static void DescrambleSerialSector(Span<byte> sector)
    {
        // ECMA-130 Annex B: x^15 + x + 1, seed 1 after sync, LSB first.
        int state = ScramblerSeed;
        for (int i = SectorSyncSize; i < RawSectorSize; i++)
        {
            int mask = 0;
            for (int bit = 0; bit < ByteBits; bit++)
            {
                mask |= (state & 1) << bit;
                state = (state >> 1) | (((state ^ (state >> 1)) & 1) << ScramblerFeedbackShift);
            }
            sector[i] ^= (byte)mask;
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void ReadSerialSector(SerialState serial, Span<byte> destination, Span<byte> subheader)
    {
        if (!subheader.IsEmpty) serial.Frame.AsSpan(XaSubheaderOffset, subheader.Length).CopyTo(subheader);
        int offset = serial.Frame[SectorModeOffset] == SectorMode1 ? Mode1DataOffset : XaDataOffset;
        int available = serial.Frame[SectorModeOffset] == SectorMode1 ? Mode1DataSize : XaDataAndParitySize;
        int count = Math.Min(destination.Length, available);
        serial.Frame.AsSpan(offset, count).CopyTo(destination);
        destination[count..].Clear();
    }
}
