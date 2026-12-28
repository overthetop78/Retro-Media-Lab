using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;

internal sealed partial class SoundUnit
{
    private int OutputContextSize
    {
        get
        {
            if (_fmPresent) EnsureFm();
            int size = OutputContextHeaderSize + _fmBuffer.Length * sizeof(int) + _output.ContextSize;
            for (int i = 0; i < _mixedOutputCount; i++) size = checked(size + _mixedOutputs[i].ContextSize);
            return size;
        }
    }

    private int SaveOutputContext(Span<byte> state)
    {
        ReadOnlySpan<int> words = stackalloc int[] { OutputContextSignature, _mixedOutputCount, _fmPosition, _fmCyclesRatio, _fmCyclesCount,
            _fmCyclesBusy, _fmLast[0], _fmLast[1], _leftLowPass, _rightLowPass, _fmBuffer.Length };
        int offset = 0;
        foreach (int value in words) { WriteInt(state, ref offset, value); }
        foreach (int value in _fmBuffer) { WriteInt(state, ref offset, value); }
        offset += _output.SaveContext(state[offset..]);
        for (int i = 0; i < _mixedOutputCount; i++) offset += _mixedOutputs[i].SaveContext(state[offset..]);
        return offset;
    }

    private bool TryGetOutputContextSize(ReadOnlySpan<byte> state, out int size)
    {
        size = 0;
        if (state.Length < OutputContextHeaderSize
            || BinaryPrimitives.ReadUInt32LittleEndian(state) != OutputContextSignature
            || BinaryPrimitives.ReadInt32LittleEndian(state[4..]) != _mixedOutputCount) return false;
        int bufferLength = BinaryPrimitives.ReadInt32LittleEndian(state[(OutputContextHeaderSize - sizeof(int))..]);
        // Older saves also serialized the full stereo buffer on boards without FM.
        if (bufferLength != FmBufferLength && (_fmPresent || bufferLength != 0)) return false;
        int required = OutputContextSize + (bufferLength - _fmBuffer.Length) * sizeof(int);
        if (state.Length < required) return false;
        int position = BinaryPrimitives.ReadInt32LittleEndian(state[8..]);
        if (position < 0 || position > bufferLength || (position & 1) != 0
            || BinaryPrimitives.ReadInt32LittleEndian(state[12..]) != _fmCyclesRatio) return false;
        for (int offset = 32; offset <= 36; offset += 4)
            if (BinaryPrimitives.ReadInt32LittleEndian(state[offset..]) is < short.MinValue or > short.MaxValue) return false;
        int cursor = OutputContextHeaderSize + bufferLength * sizeof(int);
        if (!_output.CanLoadContext(state[cursor..])) return false;
        cursor += _output.ContextSize;
        for (int i = 0; i < _mixedOutputCount; i++)
        {
            if (!_mixedOutputs[i].CanLoadContext(state[cursor..])) return false;
            cursor += _mixedOutputs[i].ContextSize;
        }
        size = required;
        return true;
    }

    private int LoadOutputContext(ReadOnlySpan<byte> state)
    {
        int offset = 8;
        _fmPosition = ReadInt(state, ref offset);
        _fmCyclesRatio = ReadInt(state, ref offset);
        _fmCyclesCount = ReadInt(state, ref offset);
        _fmCyclesBusy = ReadInt(state, ref offset);
        _fmLast[0] = ReadInt(state, ref offset);
        _fmLast[1] = ReadInt(state, ref offset);
        _leftLowPass = (short)ReadInt(state, ref offset);
        _rightLowPass = (short)ReadInt(state, ref offset);
        int bufferLength = ReadInt(state, ref offset);
        // Keep the original layout across a round trip without creating a synthesizer.
        if (bufferLength != _fmBuffer.Length) _fmBuffer = bufferLength == 0 ? [] : new int[bufferLength];
        for (int i = 0; i < _fmBuffer.Length; i++) _fmBuffer[i] = ReadInt(state, ref offset);
        offset += _output.LoadContext(state[offset..]);
        for (int i = 0; i < _mixedOutputCount; i++) offset += _mixedOutputs[i].LoadContext(state[offset..]);
        return offset;
    }
}
