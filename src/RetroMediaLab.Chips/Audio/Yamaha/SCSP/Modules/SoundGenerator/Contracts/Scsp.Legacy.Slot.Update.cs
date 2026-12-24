namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private delegate void LegacySlotUpdate(Scsp chip, ref LegacySlot slot,
        Span<int> left, Span<int> right, int length);
}
