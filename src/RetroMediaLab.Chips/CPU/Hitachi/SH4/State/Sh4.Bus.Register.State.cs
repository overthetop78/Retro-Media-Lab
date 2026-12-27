namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4BusStateController
{
    private readonly Sh4Platform _platform;
    private bool _arcadePort;
    internal uint[] Registers { get; } = new uint[RegisterCount];
}
