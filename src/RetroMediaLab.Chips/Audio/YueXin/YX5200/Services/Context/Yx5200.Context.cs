using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    public int ContextSize => checked(Yx5200ContextConstants.Size + _txBytes.Count);

    public static int GetSavedContextSize(ReadOnlySpan<byte> header)
    {
        if (header.Length < sizeof(uint))
            throw new ArgumentException(null, nameof(header));
        if (BinaryPrimitives.ReadUInt32LittleEndian(header) != Yx5200ContextConstants.Magic)
            return Yx5200ContextConstants.LegacySize;
        if (header.Length < Yx5200ContextConstants.HeaderSize
            || BinaryPrimitives.ReadInt32LittleEndian(header[Yx5200ContextConstants.VersionOffset..]) != Yx5200ContextConstants.Version)
            throw new ArgumentException(null, nameof(header));
        int size = BinaryPrimitives.ReadInt32LittleEndian(header[Yx5200ContextConstants.SizeOffset..]);
        if (size < Yx5200ContextConstants.Size)
            throw new ArgumentException(null, nameof(header));
        return size;
    }

    public int SaveContext(Span<byte> state)
    {
        int size = ContextSize;
        if (state.Length < size)
            throw new ArgumentException(null, nameof(state));
        BinaryPrimitives.WriteUInt32LittleEndian(state, Yx5200ContextConstants.Magic);
        BinaryPrimitives.WriteInt32LittleEndian(state[Yx5200ContextConstants.VersionOffset..], Yx5200ContextConstants.Version);
        BinaryPrimitives.WriteInt32LittleEndian(state[Yx5200ContextConstants.SizeOffset..], size);
        Span<byte> payload = state[Yx5200ContextConstants.HeaderSize..];
        WriteState(payload);
        BinaryPrimitives.WriteUInt64LittleEndian(payload[Yx5200ContextConstants.SamplePositionOffset..], _track?.SamplePosition ?? 0);
        state[Yx5200ContextConstants.PlaybackStateOffset] = (byte)_playbackState;
        state[Yx5200ContextConstants.TxCycleOffset] = _txCycle;
        state[Yx5200ContextConstants.TxByteOffset] = _txByte;
        BinaryPrimitives.WriteInt32LittleEndian(state[Yx5200ContextConstants.TxCountOffset..], _txBytes.Count);
        state[Yx5200ContextConstants.DeviceOffset] = (byte)_selectedDevice;
        state[Yx5200ContextConstants.KindOffset] = (byte)_trackAddress.Kind;
        BinaryPrimitives.WriteUInt16LittleEndian(state[Yx5200ContextConstants.FolderOffset..], _trackAddress.Folder);
        state[Yx5200ContextConstants.ModeOffset] = (byte)_mode;
        BinaryPrimitives.WriteInt32LittleEndian(state[Yx5200ContextConstants.RandomSeedOffset..], _randomSeed);
        state.Slice(Yx5200ContextConstants.BackgroundFlagOffset,
            Yx5200ContextConstants.Size - Yx5200ContextConstants.BackgroundFlagOffset).Clear();
        if (_backgroundTrack is not null)
        {
            state[Yx5200ContextConstants.BackgroundFlagOffset] = 1;
            state[Yx5200ContextConstants.BackgroundKindOffset] = (byte)_backgroundAddress.Kind;
            BinaryPrimitives.WriteUInt16LittleEndian(state[Yx5200ContextConstants.BackgroundFolderOffset..], _backgroundAddress.Folder);
            BinaryPrimitives.WriteUInt16LittleEndian(state[Yx5200ContextConstants.BackgroundIndexOffset..], _backgroundAddress.Index);
            state[Yx5200ContextConstants.BackgroundModeOffset] = (byte)_backgroundMode;
            state[Yx5200ContextConstants.BackgroundLoopOffset] = _backgroundLoop;
            BinaryPrimitives.WriteUInt64LittleEndian(state[Yx5200ContextConstants.BackgroundPositionOffset..], _backgroundTrack.SamplePosition);
        }
        state[Yx5200ContextConstants.EqualizerOffset] = (byte)_equalizerPreset;
        state[Yx5200ContextConstants.AmplifierEnabledOffset] = _amplifierEnabled ? (byte)1 : (byte)0;
        state[Yx5200ContextConstants.AmplifierGainOffset] = _amplifierGain;
        state[Yx5200ContextConstants.AdKey1Offset] = _adKey1;
        state[Yx5200ContextConstants.AdKey2Offset] = _adKey2;
        state[Yx5200ContextConstants.KeyModeOffset] = _interruptibleKeys ? (byte)1 : (byte)0;
        state[Yx5200ContextConstants.RemotePendingOffset] = _remoteNumberPending ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteUInt16LittleEndian(state[Yx5200ContextConstants.RemoteNumberOffset..], _remoteNumber);
        int offset = Yx5200ContextConstants.Size;
        foreach (byte value in _txBytes)
            state[offset++] = value;
        return size;
    }

    private static bool IsValidBackgroundAddress(ReadOnlySpan<byte> state)
    {
        var kind = (Yx5200MediaKind)state[Yx5200ContextConstants.BackgroundKindOffset];
        ushort folder = BinaryPrimitives.ReadUInt16LittleEndian(state[Yx5200ContextConstants.BackgroundFolderOffset..]);
        ushort index = BinaryPrimitives.ReadUInt16LittleEndian(state[Yx5200ContextConstants.BackgroundIndexOffset..]);
        if (index == 0) return false;
        return kind switch
        {
            Yx5200MediaKind.Index => folder == 0 && index <= Yx5200MediaConstants.MaximumTrackIndex,
            Yx5200MediaKind.Mp3 => folder == 0,
            Yx5200MediaKind.Folder => folder is > 0 and <= Yx5200MediaConstants.MaximumFolder && index <= (folder > Yx5200MediaConstants.MaximumExtendedFolder ? Yx5200MediaConstants.MaximumFolderTrackIndex : Yx5200MediaConstants.MaximumExtendedFolderTrackIndex),
            _ => false
        };
    }

    public int LoadContext(ReadOnlySpan<byte> state)
    {
        int size = GetSavedContextSize(state);
        if (state.Length < size)
            throw new ArgumentException(null, nameof(state));
        bool legacy = size == Yx5200ContextConstants.LegacySize;
        ReadOnlySpan<byte> payload = legacy ? state : state[Yx5200ContextConstants.HeaderSize..];
        byte enabled = payload[Yx5200ContextConstants.PlaybackEnabledOffset];
        ushort index = BinaryPrimitives.ReadUInt16LittleEndian(payload[Yx5200ContextConstants.TrackIndexOffset..]);
        Yx5200PlaybackState savedState = legacy
            ? enabled != 0 ? Yx5200PlaybackState.Playing : index != 0 ? Yx5200PlaybackState.Paused : Yx5200PlaybackState.Stopped
            : (Yx5200PlaybackState)state[Yx5200ContextConstants.PlaybackStateOffset];
        Yx5200MediaDevice device = legacy ? _selectedDevice : (Yx5200MediaDevice)state[Yx5200ContextConstants.DeviceOffset];
        Yx5200MediaKind kind = legacy ? Yx5200MediaKind.Index : (Yx5200MediaKind)state[Yx5200ContextConstants.KindOffset];
        ushort folder = legacy ? (ushort)0 : BinaryPrimitives.ReadUInt16LittleEndian(state[Yx5200ContextConstants.FolderOffset..]);
        Yx5200PlaybackMode mode = legacy ? payload[Yx5200ContextConstants.PlaybackLoopOffset] != 0 ? Yx5200PlaybackMode.RepeatOne : Yx5200PlaybackMode.Single
            : (Yx5200PlaybackMode)state[Yx5200ContextConstants.ModeOffset];
        int txCount = legacy ? 0 : BinaryPrimitives.ReadInt32LittleEndian(state[Yx5200ContextConstants.TxCountOffset..]);
        if (payload[Yx5200ContextConstants.RxCycleOffset] > Yx5200UartConstants.StopCycle
            || payload[Yx5200ContextConstants.RxCounterOffset] >= (_requireChecksum ? Yx5200UartConstants.FrameLength : Yx5200UartConstants.ShortFrameLength)
            || enabled > 1 || payload[Yx5200ContextConstants.PlaybackLoopOffset] > 1
            || payload[Yx5200ContextConstants.AudioEnabledOffset] > 1
            || payload[Yx5200ContextConstants.PlaybackVolumeOffset] > Yx5200AudioConstants.MaximumVolume
            || (kind == Yx5200MediaKind.Index && index > Yx5200MediaConstants.MaximumTrackIndex)
            || !Enum.IsDefined(device) || device == Yx5200MediaDevice.Sleep
            || !Enum.IsDefined(kind) || folder > Yx5200MediaConstants.MaximumFolder || !Enum.IsDefined(mode)
            || (!legacy && (state[Yx5200ContextConstants.EqualizerOffset] > (byte)Yx5200EqualizerPreset.Bass
                || state[Yx5200ContextConstants.AmplifierEnabledOffset] > 1
                || state[Yx5200ContextConstants.AmplifierGainOffset] > Yx5200AudioConstants.MaximumAmplifierGain
                || state[Yx5200ContextConstants.AdKey1Offset] > Yx5200InputKeysConstants.LastFirstInputKey
                || (state[Yx5200ContextConstants.AdKey2Offset] != 0 && state[Yx5200ContextConstants.AdKey2Offset] is < Yx5200InputKeysConstants.FirstSecondInputKey or > Yx5200InputKeysConstants.LastSecondInputKey)
                || state[Yx5200ContextConstants.KeyModeOffset] > 1 || state[Yx5200ContextConstants.RemotePendingOffset] > 1
                || BinaryPrimitives.ReadUInt16LittleEndian(state[Yx5200ContextConstants.RemoteNumberOffset..]) > Yx5200MediaConstants.MaximumTrackIndex))
            || (kind != Yx5200MediaKind.Folder && folder != 0)
            || (kind == Yx5200MediaKind.Folder && (folder == 0 || index > (folder > Yx5200MediaConstants.MaximumExtendedFolder ? Yx5200MediaConstants.MaximumFolderTrackIndex : Yx5200MediaConstants.MaximumExtendedFolderTrackIndex)))
            || !Enum.IsDefined(savedState)
            || (savedState == Yx5200PlaybackState.Playing) != (enabled != 0)
            || ((savedState == Yx5200PlaybackState.Playing || savedState == Yx5200PlaybackState.Paused) && index == 0)
            || (!legacy && (txCount < 0 || txCount != size - Yx5200ContextConstants.Size
                || state[Yx5200ContextConstants.TxCycleOffset] > Yx5200UartConstants.StopCycle)))
            throw new ArgumentException(null, nameof(state));

        if (_transmitConnected && txCount > _transmitBufferLimit)
            throw new ArgumentException(null, nameof(state));
        bool hasBackground = !legacy && state[Yx5200ContextConstants.BackgroundFlagOffset] != 0;
        if (!legacy && (state[Yx5200ContextConstants.BackgroundFlagOffset] > 1
            || (hasBackground && (kind != Yx5200MediaKind.Advertisement
                || state[Yx5200ContextConstants.BackgroundKindOffset] > (byte)Yx5200MediaKind.Mp3
                || state[Yx5200ContextConstants.BackgroundModeOffset] > (byte)Yx5200PlaybackMode.Random
                || state[Yx5200ContextConstants.BackgroundLoopOffset] > 1
                || !IsValidBackgroundAddress(state)))))
            throw new ArgumentException(null, nameof(state));
        bool completed = false;
        try
        {
            UnloadAllTracks();
            ReadState(payload);
            ulong position = BinaryPrimitives.ReadUInt64LittleEndian(payload[Yx5200ContextConstants.SamplePositionOffset..]);
            _trackIndex = 0;
            _equalizerPreset = legacy ? Yx5200EqualizerPreset.Normal : (Yx5200EqualizerPreset)state[Yx5200ContextConstants.EqualizerOffset];
            _amplifierEnabled = !legacy && state[Yx5200ContextConstants.AmplifierEnabledOffset] != 0;
            _amplifierGain = legacy ? (byte)0 : state[Yx5200ContextConstants.AmplifierGainOffset];
            _adKey1 = legacy ? (byte)0 : state[Yx5200ContextConstants.AdKey1Offset];
            _adKey2 = legacy ? (byte)0 : state[Yx5200ContextConstants.AdKey2Offset];
            _interruptibleKeys = legacy || state[Yx5200ContextConstants.KeyModeOffset] != 0;
            _remoteNumberPending = !legacy && state[Yx5200ContextConstants.RemotePendingOffset] != 0;
            _remoteNumber = legacy ? (ushort)0 : BinaryPrimitives.ReadUInt16LittleEndian(state[Yx5200ContextConstants.RemoteNumberOffset..]);
            _selectedDevice = device;
            _trackAddress = new(device, kind, folder, index);
            _mode = mode;
            _randomSeed = legacy ? 1 : BinaryPrimitives.ReadInt32LittleEndian(state[Yx5200ContextConstants.RandomSeedOffset..]);
            if (index != 0)
            {
                LoadTrack(index, _playbackLoop);
                if (_track is not null)
                {
                    _track.SeekSample(position);
                    _playbackState = savedState;
                }
            }
            else _playbackState = savedState;
            if (hasBackground && _track is not null)
            {
                _backgroundAddress = new(device, (Yx5200MediaKind)state[Yx5200ContextConstants.BackgroundKindOffset],
                    BinaryPrimitives.ReadUInt16LittleEndian(state[Yx5200ContextConstants.BackgroundFolderOffset..]),
                    BinaryPrimitives.ReadUInt16LittleEndian(state[Yx5200ContextConstants.BackgroundIndexOffset..]));
                IYx5200AudioPlayback? background = null;
                bool transferred = false;
                try
                {
                    if (_media.OpenTrack(_backgroundAddress, _cancellation, out background) && background is not null
                        && background.Channels is > 0 and <= Yx5200AudioConstants.MaximumChannels)
                    {
                        background.TrySetEqualizer(_equalizerPreset);
                        background.SeekSample(BinaryPrimitives.ReadUInt64LittleEndian(state[Yx5200ContextConstants.BackgroundPositionOffset..]));
                        _backgroundMode = (Yx5200PlaybackMode)state[Yx5200ContextConstants.BackgroundModeOffset];
                        _backgroundLoop = state[Yx5200ContextConstants.BackgroundLoopOffset];
                        _backgroundTrack = background;
                        transferred = true;
                    }
                }
                finally { if (!transferred) background?.Dispose(); }
            }
            _txBytes.Clear();
            HostTransmitOverflowed = false;
            _txCycle = legacy || !_transmitConnected ? (byte)0 : state[Yx5200ContextConstants.TxCycleOffset];
            _txByte = legacy || !_transmitConnected ? (byte)0 : state[Yx5200ContextConstants.TxByteOffset];
            for (int i = 0; _transmitConnected && i < txCount; i++)
                _txBytes.Enqueue(state[Yx5200ContextConstants.Size + i]);
            completed = true;
            return size;
        }
        finally { if (!completed) UnloadAllTracks(); }
    }
}
