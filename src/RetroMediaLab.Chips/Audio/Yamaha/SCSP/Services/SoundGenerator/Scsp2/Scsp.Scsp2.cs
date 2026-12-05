using System.Runtime.ExceptionServices;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private const int Scsp2TableLength = 1024;
    private const int Scsp2FractionBits = 10;
    private const int Scsp2DecayStart = 1024 << Scsp2FractionBits;
    private const int Scsp2DecayEnd = (2048 << Scsp2FractionBits) - 1;
    private const int Scsp2AttackTime = 8 * 44100;
    private const int Scsp2DecayTime = 12 * Scsp2AttackTime;

    private enum Scsp2EnvelopePhase { Release, Sustain, Decay, Attack }

    private delegate void Scsp2AudioGenerator(Scsp chip, ref Scsp2Slot slot, Span<int> left, Span<int> right);

    private readonly Scsp2Slot[] _scsp2Slots = new Scsp2Slot[32];
    private readonly int[] _scsp2Envelope = new int[2 * Scsp2TableLength];
    private readonly int[,] _scsp2Amplitude = new int[4, Scsp2TableLength];
    private readonly int[,] _scsp2Frequency = new int[4, Scsp2TableLength];
    private readonly int[] _scsp2LfoStep = new int[32];
    private readonly int[] _scsp2AttackRate = new int[78];
    private readonly int[] _scsp2DecayRate = new int[78];
    private readonly int[] _scsp2TotalLevel = new int[256];

    private uint _scspSampleTimer;
    private bool _dmaActive;

    public uint ExecuteScspCycles(uint cycles)
    {
        uint sampleCount = 0;
        uint cyclesLeft = cycles;
        while (cyclesLeft > 0)
        {
            uint sliceCycles = Math.Min(cyclesLeft, 256u - _scspSampleTimer);

            ExecuteSoundCpu((int)sliceCycles);

            _scspSampleTimer += sliceCycles;
            uint samples = _scspSampleTimer >> 8;
            _scspSampleTimer &= 0xFF;
            cyclesLeft -= sliceCycles;
            sampleCount += samples;

            UpdateTimers(samples);
        }

        return sampleCount;
    }
}
