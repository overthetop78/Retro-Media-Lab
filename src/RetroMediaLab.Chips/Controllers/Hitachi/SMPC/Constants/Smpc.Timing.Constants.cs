namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    private const int CommandLeadMicroseconds = 23;
    private const int StandardCommandMicroseconds = 30;
    private const int CdCommandMicroseconds = 40;
    private const int SmemCommandMicroseconds = 40;
    private const int SetTimeCommandMicroseconds = 118;
    private const int StatusCommandMicroseconds = 300;
    private const int IntbackOptimizationMarginMicroseconds = 1000;
    private const byte IntbackOptimizationDisableMask = 2;
    private const int IntbackMaximumMicroseconds = 320_000;
    private const int SystemCommandMicroseconds = 100_000;
}
