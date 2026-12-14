using RetroMediaLab.Chips.Network.Rockwell.R6785;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal static class DreamcastModemRevisions
{
    internal const string R678517Id = "r6785-17";
    internal const string R678518Id = "r6785-18";
    internal const string R678519Id = "r6785-19";
    internal const string R678517Name = "R6785-17 / RP336LD";
    internal const string R678518Name = "R6785-18 / RP336LD";
    internal const string R678519Name = "R6785-19 / RP56LD";
    internal const string SelectionResource = "Emulation.Network.Value.Modem";
    internal static IReadOnlyList<EmulationOptionValue> Choices { get; } = [new(R678517Id, R678517Name, InvariantDisplayValue: R678517Name), new(R678518Id, R678518Name, InvariantDisplayValue: R678518Name), new(R678519Id, R678519Name, InvariantDisplayValue: R678519Name)];

    internal static R6785Revision Resolve(string id) => id switch
    {
        R678517Id => R6785Revision.R6785_17,
        R678518Id => R6785Revision.R6785_18,
        R678519Id => R6785Revision.R6785_19,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)};
}
