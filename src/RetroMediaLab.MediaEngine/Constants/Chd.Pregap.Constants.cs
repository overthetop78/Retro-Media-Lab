namespace RetroMediaLab.MediaEngine.Images.Formats.Common.Chd;

internal static class ChdPregapConstants
{
    internal const string NoSubchannels = "NONE";
    internal const string SeparatedSubchannels = "RW";
    internal const string InterleavedSubchannels = "RW_RAW";
    internal const char StoredTypePrefix = 'V';
    internal const string TypeKey = "PGTYPE";
    internal const string SubtypeKey = "PGSUB";
    internal const string UnsupportedSubtype = "Unsupported CHD subchannel type '{0}'.";
}
