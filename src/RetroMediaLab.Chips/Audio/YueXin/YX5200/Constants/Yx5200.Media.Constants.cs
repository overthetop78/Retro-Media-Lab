namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private static class Yx5200MediaConstants
    {
        internal const ushort MaximumTrackIndex = 2999;
        internal const ushort MaximumFolder = 99;
        internal const ushort MaximumExtendedFolder = 15;
        internal const ushort MaximumFolderTrackIndex = 255;
        internal const ushort MaximumExtendedFolderTrackIndex = 4095;
        internal const int FolderParameterShift = 8;
        internal const int ExtendedFolderParameterShift = 12;
    }
}
