using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private enum LegacyEnvelopePhase : uint { Attack, Decay, Sustain, Release }
    private enum LegacyEnvelopeStep { None, Attack, Decay, Sustain, Release }
    private delegate void LegacyEnvelopeEvent(ref LegacySlot slot);

    private readonly record struct LegacyRatePointer(int[]? Table, int Offset);

    private readonly int[] _legacyStack = new int[32 * 2];
    private readonly LegacySlot[] _legacySlots = new LegacySlot[32];

}
