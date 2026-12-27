namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct ErrorDefinition(
        ErrorCode Code, string Id, string LocalizationKey);
}
