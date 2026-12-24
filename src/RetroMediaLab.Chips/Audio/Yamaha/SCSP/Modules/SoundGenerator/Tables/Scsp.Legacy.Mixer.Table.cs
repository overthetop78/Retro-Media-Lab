namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    // Frequency modulation, envelope modulation, sample width, left, right.
    private static readonly LegacySlotUpdate[,,,,] LegacySlotUpdates =
    {
        {
            {
                {
                    { MixLegacySlotNull, MixLegacySlot8BitR },
                    { MixLegacySlot8BitL, MixLegacySlot8BitLR },
                },
                {
                    { MixLegacySlotNull, MixLegacySlot16BitR },
                    { MixLegacySlot16BitL, MixLegacySlot16BitLR },
                },
            },
            {
                {
                    { MixLegacySlotENull, MixLegacySlotE8BitR },
                    { MixLegacySlotE8BitL, MixLegacySlotE8BitLR },
                },
                {
                    { MixLegacySlotENull, MixLegacySlotE16BitR },
                    { MixLegacySlotE16BitL, MixLegacySlotE16BitLR },
                },
            },
        },
        {
            {
                {
                    { MixLegacySlotFNull, MixLegacySlotF8BitR },
                    { MixLegacySlotF8BitL, MixLegacySlotF8BitLR },
                },
                {
                    { MixLegacySlotFNull, MixLegacySlotF16BitR },
                    { MixLegacySlotF16BitL, MixLegacySlotF16BitLR },
                },
            },
            {
                {
                    { MixLegacySlotFENull, MixLegacySlotFE8BitR },
                    { MixLegacySlotFE8BitL, MixLegacySlotFE8BitLR },
                },
                {
                    { MixLegacySlotFENull, MixLegacySlotFE16BitR },
                    { MixLegacySlotFE16BitL, MixLegacySlotFE16BitLR },
                },
            },
        },
    };
}
