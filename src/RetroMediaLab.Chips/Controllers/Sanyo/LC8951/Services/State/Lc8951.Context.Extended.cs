using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private uint _signalGeneration;

    public bool CanLoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length < ContextSize) return false;
        ReadOnlySpan<byte> data = state[LegacyContextSize..];
        if (BinaryPrimitives.ReadUInt32LittleEndian(data) != ExtendedSignature || data[ContextVersionOffset] != ExtendedVersion || data[ContextReservedOffset] != 0
            || data[ContextProfileOffset] != (byte)Profile || data[ContextFeaturesOffset] > ContextFeatureMask
            || BinaryPrimitives.ReadUInt16LittleEndian(data[ContextHostSizeOffset..]) != HostContextSize
            || BinaryPrimitives.ReadUInt16LittleEndian(data[ContextSerialSizeOffset..]) != SerialContextSize
            || BinaryPrimitives.ReadUInt32LittleEndian(data[ContextTotalSizeOffset..]) != ContextSize) return false;
        if ((data[ContextFeaturesOffset] & ContextHostFeature) != 0)
        {
            ReadOnlySpan<byte> host = data[ExtendedHeaderSize..];
            if (host[HostCommandHeadOffset] >= CommandFifoCapacity || host[HostCommandCountOffset] > CommandFifoCapacity || host[HostStatusHeadOffset] >= StatusCapacity || host[HostStatusCountOffset] > StatusCapacity
                || (host[HostControlOffset] & ~Control2Mask) != 0 || (Profile == Lc8951Profile.Lc8951 && host[HostControlOffset] != 0)
                || (BinaryPrimitives.ReadUInt16LittleEndian(host[HostFlagsOffset..]) & ~HostFlagsMask) != 0) return false;
            int flags = BinaryPrimitives.ReadUInt16LittleEndian(host[HostFlagsOffset..]);
            bool accepted = (flags & HostAcceptedFlag) != 0;
            if (accepted && ((flags & HostReadFlag) != 0
                || ((flags & HostSelectedFlag) != 0) != ((flags & HostReadDataFlag) != 0))) return false;
            if (!accepted && (flags & HostLastFlag) != 0) return false;
            if (Profile == Lc8951Profile.Lc8951 && (flags & HostStopFlag) != 0) return false;
        }
        if ((data[ContextFeaturesOffset] & ContextSerialFeature) != 0)
        {
            ReadOnlySpan<byte> serial = data[(ExtendedHeaderSize + HostContextSize)..];
            int flags = BinaryPrimitives.ReadUInt16LittleEndian(serial);
            if ((flags & ~SerialFlagsMask) != 0 || (flags & SerialReservedFormat) == SerialReservedFormat || serial[SerialBitsOffset] > SerialWordBits || serial[SerialSyncOffset] > SectorSyncSize - 1
                || BinaryPrimitives.ReadUInt16LittleEndian(serial[SerialPositionOffset..]) >= RawSectorSize) return false;
            if ((serial[SerialWordStatus0Offset] & ~StatusShortWord) != 0 || (serial[SerialWordStatus3Offset] & ~StatusLongWord) != 0) return false;
            int position = BinaryPrimitives.ReadUInt16LittleEndian(serial[SerialPositionOffset..]);
            if (position != 0 && position < SectorSyncSize && (flags & SerialSynchronizedFlag) == 0) return false;
            if (BinaryPrimitives.ReadUInt16LittleEndian(serial[SerialClocksOffset..]) < serial[SerialBitsOffset]) return false;
        }
        return CanLoadDecoderContext(data, data[ContextFeaturesOffset]);
    }

    private void SaveExtendedContext(Span<byte> data)
    {
        data = data[..(ContextSize - LegacyContextSize)];
        data.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(data, ExtendedSignature);
        data[ContextVersionOffset] = ExtendedVersion;
        data[ContextProfileOffset] = (byte)Profile;
        data[ContextFeaturesOffset] = (byte)((_hostState is null ? 0 : ContextHostFeature) | (_serialState is null ? 0 : ContextSerialFeature)
            | (_decoderSector is null ? 0 : ContextDecoderSectorFeature) | (_erasureRam is null ? 0 : ContextErasureRamFeature));
        BinaryPrimitives.WriteUInt16LittleEndian(data[ContextHostSizeOffset..], HostContextSize);
        BinaryPrimitives.WriteUInt16LittleEndian(data[ContextSerialSizeOffset..], SerialContextSize);
        BinaryPrimitives.WriteUInt32LittleEndian(data[ContextTotalSizeOffset..], ContextSize);
        if (_hostState is { } host)
        {
            Span<byte> target = data.Slice(ExtendedHeaderSize, HostContextSize);
            target[HostCommandHeadOffset] = (byte)host.CommandHead; target[HostCommandCountOffset] = (byte)host.CommandCount;
            target[HostStatusHeadOffset] = (byte)host.StatusHead; target[HostStatusCountOffset] = (byte)host.StatusCount;
            target[HostControlOffset] = host.Control2; target[HostOutputOffset] = host.Output;
            int flags = (host.StatusTriggered ? HostTriggeredFlag : 0) | (host.BufferStopPending ? HostStopFlag : 0)
                | (host.EnableHigh ? HostEnableFlag : 0) | (host.ReadHigh ? HostReadFlag : 0) | (host.WriteHigh ? HostWriteFlag : 0)
                | (host.DataSelected ? HostSelectedFlag : 0) | (host.ReadAccepted ? HostAcceptedFlag : 0) | (host.ReadData ? HostReadDataFlag : 0) | (host.LastRead ? HostLastFlag : 0);
            BinaryPrimitives.WriteUInt16LittleEndian(target[HostFlagsOffset..], (ushort)flags);
            host.Commands.CopyTo(target[HostCommandsOffset..]); host.Status.CopyTo(target[HostStatusOffset..]);
        }
        if (_serialState is { } serial)
        {
            Span<byte> target = data[(ExtendedHeaderSize + HostContextSize)..];
            int flags = (serial.Csel ? SerialCselFlag : 0) | (serial.Lmsel ? SerialLmselFlag : 0) | (serial.Bck ? SerialBckFlag : 0)
                | (serial.Lrck ? SerialLrckFlag : 0) | (serial.Data ? SerialDataFlag : 0) | (serial.C2 ? SerialC2Flag : 0)
                | (serial.Synchronized ? SerialSynchronizedFlag : 0) | (serial.HasWordCycle ? SerialWordCycleFlag : 0);
            BinaryPrimitives.WriteUInt16LittleEndian(target, (ushort)flags);
            target[SerialWordStatus0Offset] = serial.WordStatus0; target[SerialWordStatus3Offset] = serial.WordStatus3;
            BinaryPrimitives.WriteInt32LittleEndian(target[SerialWordCycleOffset..], serial.WordCycle);
            target[SerialBitsOffset] = (byte)serial.Bits; target[SerialSyncOffset] = (byte)serial.SyncCount;
            BinaryPrimitives.WriteUInt16LittleEndian(target[SerialShiftOffset..], serial.Shift);
            BinaryPrimitives.WriteUInt16LittleEndian(target[SerialErrorShiftOffset..], serial.ErrorShift);
            BinaryPrimitives.WriteUInt16LittleEndian(target[SerialClocksOffset..], serial.Clocks);
            BinaryPrimitives.WriteUInt16LittleEndian(target[SerialPositionOffset..], (ushort)serial.Position);
            BinaryPrimitives.WriteUInt32LittleEndian(target[SerialCountOffset..], serial.SectorCount);
            serial.Frame.CopyTo(target[SerialFrameOffset..]); serial.Errors.CopyTo(target[(SerialFrameOffset + RawSectorSize)..]);
        }
        SaveDecoderContext(data);
    }

    private void LoadExtendedContext(ReadOnlySpan<byte> data)
    {
        if ((data[ContextFeaturesOffset] & ContextHostFeature) != 0)
        {
            ReadOnlySpan<byte> source = data[ExtendedHeaderSize..];
            HostState host = _hostState ??= new();
            host.CommandHead = source[HostCommandHeadOffset]; host.CommandCount = source[HostCommandCountOffset];
            host.StatusHead = source[HostStatusHeadOffset]; host.StatusCount = source[HostStatusCountOffset];
            host.Control2 = source[HostControlOffset]; host.Output = source[HostOutputOffset];
            int flags = BinaryPrimitives.ReadUInt16LittleEndian(source[HostFlagsOffset..]);
            host.StatusTriggered = (flags & HostTriggeredFlag) != 0; host.BufferStopPending = (flags & HostStopFlag) != 0;
            host.EnableHigh = (flags & HostEnableFlag) != 0; host.ReadHigh = (flags & HostReadFlag) != 0; host.WriteHigh = (flags & HostWriteFlag) != 0;
            host.DataSelected = (flags & HostSelectedFlag) != 0; host.ReadAccepted = (flags & HostAcceptedFlag) != 0;
            host.ReadData = (flags & HostReadDataFlag) != 0; host.LastRead = (flags & HostLastFlag) != 0;
            source.Slice(HostCommandsOffset, CommandFifoCapacity).CopyTo(host.Commands); source.Slice(HostStatusOffset, ExtendedStatusCapacity).CopyTo(host.Status);
        }
        else _hostState = null;
        if ((data[ContextFeaturesOffset] & ContextSerialFeature) != 0)
        {
            ReadOnlySpan<byte> source = data[(ExtendedHeaderSize + HostContextSize)..];
            SerialState serial = _serialState ??= new();
            int flags = BinaryPrimitives.ReadUInt16LittleEndian(source);
            serial.Csel = (flags & SerialCselFlag) != 0; serial.Lmsel = (flags & SerialLmselFlag) != 0;
            serial.Bck = (flags & SerialBckFlag) != 0; serial.Lrck = (flags & SerialLrckFlag) != 0;
            serial.Data = (flags & SerialDataFlag) != 0; serial.C2 = (flags & SerialC2Flag) != 0;
            serial.Bits = source[SerialBitsOffset]; serial.SyncCount = source[SerialSyncOffset];
            serial.Shift = BinaryPrimitives.ReadUInt16LittleEndian(source[SerialShiftOffset..]);
            serial.ErrorShift = BinaryPrimitives.ReadUInt16LittleEndian(source[SerialErrorShiftOffset..]);
            serial.Clocks = BinaryPrimitives.ReadUInt16LittleEndian(source[SerialClocksOffset..]);
            serial.Position = BinaryPrimitives.ReadUInt16LittleEndian(source[SerialPositionOffset..]);
            serial.SectorCount = BinaryPrimitives.ReadUInt32LittleEndian(source[SerialCountOffset..]);
            source.Slice(SerialFrameOffset, RawSectorSize).CopyTo(serial.Frame); source.Slice(SerialFrameOffset + RawSectorSize, SerialErrorBytes).CopyTo(serial.Errors);
            serial.Decoding = false;
            serial.Synchronized = (flags & SerialSynchronizedFlag) != 0;
            serial.HasWordCycle = (flags & SerialWordCycleFlag) != 0;
            serial.WordStatus0 = source[SerialWordStatus0Offset]; serial.WordStatus3 = source[SerialWordStatus3Offset];
            serial.WordCycle = BinaryPrimitives.ReadInt32LittleEndian(source[SerialWordCycleOffset..]);
        }
        else _serialState = null;
        LoadDecoderContext(data, data[ContextFeaturesOffset]);
    }
}
