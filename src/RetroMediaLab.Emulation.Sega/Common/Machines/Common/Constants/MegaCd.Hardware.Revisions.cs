using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

namespace RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;

internal static class MegaCdHardwareRevisions
{
    internal sealed record Revision(string Id, string Name, Lc8951Profile Profile);
    internal const string OriginalId = "mega-cd-original";
    internal const string FunaiId = "mega-cd-ii-funai";
    internal const string SonyId = "mega-cd-ii-sony";
    internal const string OriginalName = "Mega-CD / Sega CD — LC8951";
    internal const string FunaiName = "Mega-CD II / Sega CD II (FUNAI) — LC89515";
    internal const string SonyName = "Mega-CD II / Sega CD II (SONY) — LC89515";
    internal static IReadOnlyList<Revision> Original { get; } =
        [new(OriginalId, OriginalName, Lc8951Profile.Lc8951)];
    internal static IReadOnlyList<Revision> Second { get; } =
        [new(FunaiId, FunaiName, Lc8951Profile.Lc89515), new(SonyId, SonyName, Lc8951Profile.Lc89515)];

    internal static Revision Resolve(string? id, bool second)
    {
        IReadOnlyList<Revision> revisions = second ? Second : Original;
        if (id is null) return revisions[0];
        return revisions.FirstOrDefault(revision => revision.Id == id)
            ?? throw new ArgumentException(RetroMediaLab.Emulation.Sega.Common.Exceptions.ErrorMessages.InvalidOptionValue(id, SettingsConstants.MegaCdRevision), nameof(id));
    }
}
