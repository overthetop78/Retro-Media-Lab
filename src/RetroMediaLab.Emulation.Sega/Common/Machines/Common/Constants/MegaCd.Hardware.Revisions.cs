using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;
using RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

namespace RetroMediaLab.Emulation.Sega.Common.Machines.Common.Constants;

internal static class MegaCdHardwareRevisions
{
    internal sealed record Revision(
        string Id,
        string Name,
        string BoardReference,
        Lc8951Profile Profile,
        MceRevision Mce);

    internal const string Board8378015Id = "mega-cd-837-8015-mce1";
    internal const string Board837801501Id = "mega-cd-837-8015-01-mce2";
    internal const string Board8378952Mce2Id = "mega-cd-837-8952-mce2";
    internal const string Board8378952Mce3Id = "mega-cd-837-8952-mce3";
    internal const string Funai2A01Id = "mega-cd-be2200g02a01-mce2";
    internal const string Funai2A02Id = "mega-cd-be2200g02a02-mce3";
    internal const string Funai2B02Id = "mega-cd-be2200g02b02-mce3";
    internal const string Funai2C02Id = "mega-cd-be2200g02c02-mce3";
    internal const string Funai2C22Id = "mega-cd-be2200g02c22-mce3";
    internal const string Sega1716528CId = "mega-cd-171-6528c-mce3";

    private const string Board8378015 = "837-8015";
    private const string Board837801501 = "837-8015-01";
    private const string Board8378952 = "837-8952";
    private const string Funai2A01 = "BE2200G02A01";
    private const string Funai2A02 = "BE2200G02A02";
    private const string Funai2B02 = "BE2200G02B02";
    private const string Funai2C02 = "BE2200G02C02";
    private const string Funai2C22 = "BE2200G02C22";
    private const string Sega1716528C = "171-6528C";

    private const string Board8378015Name = "837-8015 — MCE1 / LC8951";
    private const string Board837801501Name = "837-8015-01 — MCE2 / LC8951";
    private const string Board8378952Mce2Name = "837-8952 — MCE2 / LC8951";
    private const string Board8378952Mce3Name = "837-8952 — MCE3 / LC8951";
    private const string Funai2A01Name = "BE2200G02A01 — MCE2 / LC89515";
    private const string Funai2A02Name = "BE2200G02A02 — MCE3 / LC89515";
    private const string Funai2B02Name = "BE2200G02B02 — MCE3 / LC89515";
    private const string Funai2C02Name = "BE2200G02C02 — MCE3 / LC89515";
    private const string Funai2C22Name = "BE2200G02C22 — MCE3 / LC89515";
    private const string Sega1716528CName = "171-6528C — MCE3 / LC89515";

    internal static IReadOnlyList<Revision> Original { get; } =
    [
        new(Board8378015Id, Board8378015Name, Board8378015, Lc8951Profile.Lc8951, MceRevision.Mce1),
        new(Board837801501Id, Board837801501Name, Board837801501, Lc8951Profile.Lc8951, MceRevision.Mce2),
        new(Board8378952Mce2Id, Board8378952Mce2Name, Board8378952, Lc8951Profile.Lc8951, MceRevision.Mce2),
        new(Board8378952Mce3Id, Board8378952Mce3Name, Board8378952, Lc8951Profile.Lc8951, MceRevision.Mce3)
    ];

    internal static IReadOnlyList<Revision> Second { get; } =
    [
        new(Funai2A01Id, Funai2A01Name, Funai2A01, Lc8951Profile.Lc89515, MceRevision.Mce2),
        new(Funai2A02Id, Funai2A02Name, Funai2A02, Lc8951Profile.Lc89515, MceRevision.Mce3),
        new(Funai2B02Id, Funai2B02Name, Funai2B02, Lc8951Profile.Lc89515, MceRevision.Mce3),
        new(Funai2C02Id, Funai2C02Name, Funai2C02, Lc8951Profile.Lc89515, MceRevision.Mce3),
        new(Funai2C22Id, Funai2C22Name, Funai2C22, Lc8951Profile.Lc89515, MceRevision.Mce3),
        new(Sega1716528CId, Sega1716528CName, Sega1716528C, Lc8951Profile.Lc89515, MceRevision.Mce3)
    ];

    internal static Revision Resolve(string? id, bool second)
    {
        IReadOnlyList<Revision> revisions = second ? Second : Original;
        return revisions.FirstOrDefault(revision => revision.Id == id)
            ?? throw new ArgumentException(RetroMediaLab.Emulation.Sega.Common.Exceptions.ErrorMessages.InvalidOptionValue(id ?? string.Empty, SettingsConstants.MegaCdRevision), nameof(id));
    }
}