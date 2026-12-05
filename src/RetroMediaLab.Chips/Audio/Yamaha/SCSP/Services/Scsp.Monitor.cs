using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void UpdateMonitor()
    {
        if (_accurate is not null)
        {
            int monitor = _accurate.MonitorData;
            _callAddress = monitor & 0x780;
            _envelopePhase = (monitor >> 5) & 3;
            _envelopeLevel = monitor & 31;
        }
        else if (_useNewScsp)
        {
            ref var slot = ref _slots[_monitorSlot];
            _callAddress = slot.State.SampleOffset >> 5;
            _envelopePhase = (int)slot.State.Envelope;
            _envelopeLevel = slot.State.Attenuation >> 5;
        }
        else
        {
            ref LegacySlot slot = ref _legacySlots[_monitorSlot];
            _callAddress = (int)(((slot.FrequencyCounter >> (LegacyFrequencyFractionBits + 12)) & 0xF) << 7);
            _envelopePhase = (int)slot.EnvelopePhase;
            _envelopeLevel = 0x1F - (slot.Envelope >> (10 - 5));
        }
    }

}
