namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants;
internal static class BallClockConstants
{
    internal const string FileName = "clock.bin";
    internal const string StateIdentity = BallConstants.Model + ".clock";
    internal const int Version = 2;
    internal const int HoursPerCycle = 12, SecondsPerMinute = 60, MinutesPerHour = 60;
    internal const int SecondsPerHour = SecondsPerMinute * MinutesPerHour;
    internal const int SecondsPerCycle = HoursPerCycle * SecondsPerHour;
    internal const int LegacyProgramHashBytes = 32;
}
