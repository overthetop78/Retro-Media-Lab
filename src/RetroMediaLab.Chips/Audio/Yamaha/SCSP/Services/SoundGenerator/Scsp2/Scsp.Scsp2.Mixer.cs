using System.Runtime.ExceptionServices;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    // scsp2.c, ScspGenerateAudio.
    public void GenerateScsp2Audio(Span<int> left, Span<int> right)
    {
        int samples = left.Length;
        left.Clear();
        right.Clear();
        for (int i = 0; i < _scsp2Slots.Length; i++)
        {
            ref Scsp2Slot slot = ref _scsp2Slots[i];
            if (slot.Envelope < Scsp2DecayEnd)
                slot.Generate(this, ref slot, left, right);
        }

        MixExternalBlock(left, right);
    }
}
