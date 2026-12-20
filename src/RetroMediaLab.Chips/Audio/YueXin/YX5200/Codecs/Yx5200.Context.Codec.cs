using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private void WriteState(Span<byte> state)
    {
        state[Yx5200ContextConstants.RxCycleOffset] = _rxCycle;
        state[Yx5200ContextConstants.RxCounterOffset] = _rxCounter;
        _rxBuffer.CopyTo(state[Yx5200ContextConstants.RxBufferOffset..]);
        state[Yx5200ContextConstants.PlaybackEnabledOffset] = _playbackState == Yx5200PlaybackState.Playing ? (byte)1 : (byte)0;
        state[Yx5200ContextConstants.PlaybackLoopOffset] = _playbackLoop;
        state[Yx5200ContextConstants.PlaybackVolumeOffset] = _playbackVolume;
        state[Yx5200ContextConstants.AudioEnabledOffset] = _dacEnabled ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteUInt16LittleEndian(state[Yx5200ContextConstants.TrackIndexOffset..], _trackIndex);
        BinaryPrimitives.WriteInt16LittleEndian(state[Yx5200ContextConstants.PreviousLeftOffset..], _previousLeft);
        BinaryPrimitives.WriteInt16LittleEndian(state[Yx5200ContextConstants.PreviousRightOffset..], _previousRight);
    }

    private void ReadState(ReadOnlySpan<byte> state)
    {
        _rxCycle = state[Yx5200ContextConstants.RxCycleOffset];
        _rxCounter = state[Yx5200ContextConstants.RxCounterOffset];
        state.Slice(Yx5200ContextConstants.RxBufferOffset, Yx5200UartConstants.FrameLength).CopyTo(_rxBuffer);
        _playbackState = state[Yx5200ContextConstants.PlaybackEnabledOffset] != 0 ? Yx5200PlaybackState.Playing : Yx5200PlaybackState.Stopped;
        _playbackLoop = state[Yx5200ContextConstants.PlaybackLoopOffset];
        _playbackVolume = state[Yx5200ContextConstants.PlaybackVolumeOffset];
        _dacEnabled = state[Yx5200ContextConstants.AudioEnabledOffset] != 0;
        _trackIndex = BinaryPrimitives.ReadUInt16LittleEndian(state[Yx5200ContextConstants.TrackIndexOffset..]);
        _previousLeft = BinaryPrimitives.ReadInt16LittleEndian(state[Yx5200ContextConstants.PreviousLeftOffset..]);
        _previousRight = BinaryPrimitives.ReadInt16LittleEndian(state[Yx5200ContextConstants.PreviousRightOffset..]);
    }
}
