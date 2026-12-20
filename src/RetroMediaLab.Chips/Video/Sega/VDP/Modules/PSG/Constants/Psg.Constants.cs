namespace RetroMediaLab.Chips.Video.Sega.VDP.Modules.PSG.Constants;

internal static class PsgConstants
{
    internal static ReadOnlySpan<int> Volumes =>
    [
        2800, (int)(2800 * 0.794328234), (int)(2800 * 0.630957344), (int)(2800 * 0.501187233),
        (int)(2800 * 0.398107170), (int)(2800 * 0.316227766), (int)(2800 * 0.251188643), (int)(2800 * 0.199526231),
        (int)(2800 * 0.158489319), (int)(2800 * 0.125892541), (int)(2800 * 0.1), (int)(2800 * 0.079432823),
        (int)(2800 * 0.063095734), (int)(2800 * 0.050118723), (int)(2800 * 0.039810717), 0
    ];
}
