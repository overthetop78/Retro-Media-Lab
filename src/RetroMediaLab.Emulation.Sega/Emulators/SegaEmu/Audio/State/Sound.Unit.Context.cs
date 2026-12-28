
using Ym2413 = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;
using Ym2612 = RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612;
using Ym3438 = RetroMediaLab.Chips.Audio.Yamaha.YM3438.Ym3438;
using Opll = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413.Cycle;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;

internal sealed partial class SoundUnit
{
    private int HardwareContextSize => 1 + FmContextSize + PsgContextSize + sizeof(int);
    public int ContextSize => HardwareContextSize + OutputContextSize;
    private int FmContextSize => _isMd
        ? (_configuration.UseYm3438 ? Ym3438.ContextSize + 48 * sizeof(short) + 3 * sizeof(int) : Ym2612.ContextSize)
        : (_configuration.UseOpll ? Opll.ContextSize + 39 * sizeof(int) : Ym2413.Sample.ContextSize);

    public int SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException(null, nameof(state));
        if (_fmPresent) EnsureFm();
        int offset = 1;
        if (!_fmPresent)
        {
            state[0] = (_isMd ? _configuration.UseYm3438 : _configuration.UseOpll) ? (byte)1 : (byte)0;
            _legacyFmContext!.AsSpan().CopyTo(state[offset..]);
            offset += FmContextSize;
        }
        else if (_isMd)
        {
            state[0] = _configuration.UseYm3438 ? (byte)1 : (byte)0;
            if (_configuration.UseYm3438)
            {
                offset += _ym3438!.SaveContext(state[offset..]);
                // Preserve the historical 24 stereo short slots. Only the prefix
                // preceding the current phase contributes to the next output sum.
                int left = _ym3438SumLeft, right = _ym3438SumRight;
                for (int i = 0; i < 24; i++)
                {
                    short l = i < _ym3438Cycles ? (short)Math.Clamp(left, short.MinValue, short.MaxValue) : (short)0;
                    short r = i < _ym3438Cycles ? (short)Math.Clamp(right, short.MinValue, short.MaxValue) : (short)0;
                    WriteShort(state, ref offset, l);
                    WriteShort(state, ref offset, r);
                    left -= l;
                    right -= r;
                }
                WriteInt(state, ref offset, _ym3438SampleLeft);
                WriteInt(state, ref offset, _ym3438SampleRight);
                WriteInt(state, ref offset, _ym3438Cycles);
            }
            else offset += _ym2612!.SaveContext(state[offset..]);
        }
        else
        {
            state[0] = _configuration.UseOpll ? (byte)1 : (byte)0;
            if (_configuration.UseOpll)
            {
                offset += _opll!.SaveContext(state[offset..]);
                // Keep the 36 historical accumulator slots. Only their partial sum
                // affects future output; this canonical form is readable by old hosts.
                for (int i = 0; i < 36; i++) WriteInt(state, ref offset, i == 0 ? _opllSum : 0);
                WriteInt(state, ref offset, _opllSample);
                WriteInt(state, ref offset, _opllCycles);
                WriteInt(state, ref offset, _fmOutputEnabled);
            }
            else
            {
                int fmOffset = offset;
                offset += _ym2413!.SaveContext(state[offset..]);
                state[fmOffset + 5965] = (byte)_fmOutputEnabled;
            }
        }
        offset += SavePsgContext(state[offset..]);
        WriteInt(state, ref offset, _fmCyclesStart);
        offset += SaveOutputContext(state[offset..]);
        return offset;
    }

    internal bool CanLoadContext(ReadOnlySpan<byte> state) => TryGetContextSize(state, out _);

    internal bool TryGetContextSize(ReadOnlySpan<byte> state, out int size)
    {
        size = 0;
        int headerSize = HardwareContextSize;
        if (state.Length < headerSize
            || state[0] != ((_isMd ? _configuration.UseYm3438 : _configuration.UseOpll) ? 1 : 0)
            || !CanLoadPsgContext(state.Slice(1 + FmContextSize, PsgContextSize))
            || !TryGetOutputContextSize(state[headerSize..], out int outputSize)) return false;
        size = headerSize + outputSize;
        return true;
    }

    public int LoadContext(ReadOnlySpan<byte> state) => LoadContext(state, restoreOutput: true);

    internal void RestoreOutputContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new ArgumentException(null, nameof(state));
        LoadOutputContext(state[HardwareContextSize..]);
    }

    internal int LoadContext(ReadOnlySpan<byte> state, bool restoreOutput)
    {
        if (!TryGetContextSize(state, out int size)) throw new ArgumentException(null, nameof(state));
        bool alternate = state[0] != 0;
        int fmSize = _isMd
            ? (alternate ? Ym3438.ContextSize + 48 * sizeof(short) + 3 * sizeof(int) : Ym2612.ContextSize)
            : (alternate ? Opll.ContextSize + 39 * sizeof(int) : Ym2413.Sample.ContextSize);
        if (state.Length < 1 + fmSize + PsgContextSize + sizeof(int)) throw new ArgumentException(null, nameof(state));
        if (_fmPresent) EnsureFm();
        int offset = 1;
        if (!_fmPresent)
        {
            state.Slice(offset, fmSize).CopyTo(_legacyFmContext!);
            offset += fmSize;
        }
        else if (_isMd)
        {
            if (alternate)
            {
                _ym3438 ??= new();
                offset += _ym3438.LoadContext(state[offset..]);
                Span<short> previousAccumulator = stackalloc short[48];
                for (int i = 0; i < previousAccumulator.Length; i++) previousAccumulator[i] = ReadShort(state, ref offset);
                _ym3438SampleLeft = ReadInt(state, ref offset);
                _ym3438SampleRight = ReadInt(state, ref offset);
                _ym3438Cycles = (int)(unchecked((uint)ReadInt(state, ref offset)) % 24);
                _ym3438SumLeft = _ym3438SumRight = 0;
                for (int i = 0; i < _ym3438Cycles; i++)
                {
                    _ym3438SumLeft += previousAccumulator[i * 2];
                    _ym3438SumRight += previousAccumulator[i * 2 + 1];
                }
            }
            else
            {
                _ym2612 ??= new();
                offset += _ym2612.LoadContext(state[offset..]);
            }
        }
        else if (alternate)
        {
            _opll ??= new();
            offset += _opll.LoadContext(state[offset..]);
            Span<int> previousAccumulator = stackalloc int[36];
            for (int i = 0; i < previousAccumulator.Length; i++) previousAccumulator[i] = ReadInt(state, ref offset);
            _opllSample = ReadInt(state, ref offset);
            _opllCycles = (int)(unchecked((uint)ReadInt(state, ref offset)) % 18);
            _fmOutputEnabled = ReadInt(state, ref offset) & 1;
            _opllSum = 0;
            for (int i = 0; i < _opllCycles * 2; i++)
                _opllSum = unchecked(_opllSum + previousAccumulator[i]);
        }
        else
        {
            _ym2413 ??= new();
            int fmOffset = offset;
            offset += _ym2413.LoadContext(state[offset..]);
            _fmOutputEnabled = state[fmOffset + 5965] & 1;
        }
        offset += LoadPsgContext(state[offset..]);
        _fmCyclesCount = _fmCyclesStart = ReadInt(state, ref offset);
        // The owner restores the complete buffers; PSG loading does not inject a delta.
        return restoreOutput ? offset + LoadOutputContext(state[offset..]) : size;
    }

    private static void WriteInt(Span<byte> state, ref int offset, int value)
    {
        BinaryPrimitives.WriteInt32LittleEndian(state[offset..], value); offset += sizeof(int);
    }
    private static int ReadInt(ReadOnlySpan<byte> state, ref int offset)
    {
        int value = BinaryPrimitives.ReadInt32LittleEndian(state[offset..]); offset += sizeof(int); return value;
    }
    private static void WriteShort(Span<byte> state, ref int offset, short value)
    {
        BinaryPrimitives.WriteInt16LittleEndian(state[offset..], value); offset += sizeof(short);
    }
    private static short ReadShort(ReadOnlySpan<byte> state, ref int offset)
    {
        short value = BinaryPrimitives.ReadInt16LittleEndian(state[offset..]); offset += sizeof(short); return value;
    }
}
