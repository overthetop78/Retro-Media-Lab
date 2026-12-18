using RetroMediaLab.Chips.CPU.Motorola.M68000;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp : IDisposable
{
    private readonly RegisterConnections _registers;
    private readonly bool _useNewScsp;
    private readonly bool _useScsp2;
    private readonly Scsp.Accurate? _accurate;
    public ScspEngine Engine { get; }
    public bool UseDspDynarec { get => _dsp.UseDynarec; set => _dsp.UseDynarec = value; }
    public bool UseSoundCpuDynarec
    {
        get => _soundCpu.UseDynarec;
        set => _soundCpu.UseDynarec = value;
    }
    private readonly byte[] _soundRam = new byte[0x80000];
    private readonly Scsp.Dsp _dsp;
    private readonly C68kInterface _soundCpu = new();
    private bool _soundCpuRunning;
    private int _savedSoundCpuCycles;

    private int _legacyNewCycles;

    private void MixExternalBlock(Span<int> left, Span<int> right)
    {
        if (_registers.ReadExternalBlock is not { } read) return;
        read(left.Length, out ReadOnlySpan<byte> first, out ReadOnlySpan<byte> second);
        try
        {
            int output = 0;
            Span<byte> wrapped = stackalloc byte[4];
            for (int segment = 0; segment < 2; segment++)
            {
                ReadOnlySpan<byte> data = segment == 0 ? first : second;
                int contiguousBytes = data.Length & ~3;
                for (int i = 0; i < contiguousBytes; i += 4, output++)
                {
                    left[output] += unchecked((short)((data[i + 1] << 8) | data[i]));
                    right[output] += unchecked((short)((data[i + 3] << 8) | data[i + 2]));
                }
                int tail = data.Length - contiguousBytes;
                if (segment == 0 && tail != 0)
                {
                    data[contiguousBytes..].CopyTo(wrapped);
                    second[..(4 - tail)].CopyTo(wrapped[tail..]);
                    left[output] += unchecked((short)((wrapped[1] << 8) | wrapped[0]));
                    right[output] += unchecked((short)((wrapped[3] << 8) | wrapped[2]));
                    output++;
                    second = second[(4 - tail)..];
                }
            }
        }
        finally { _registers.ReleaseExternalBlock?.Invoke(); }
    }


    private readonly byte[] _midiInput = new byte[4];
    private readonly byte[] _midiOutput = new byte[4];
    private int _midiInputCount;
    private int _midiOutputCount;

    private readonly Timer[] _timers = new Timer[3];


}
