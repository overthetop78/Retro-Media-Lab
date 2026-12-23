namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed class Sh4Configuration
{
    internal bool DynarecEnabled { get; set; } = true;
    internal int CpuCycleRatio { get; set; } = Sh4Cycles.DefaultCpuCycleRatio;
    internal int Sh4Clock { get; set; } = 200;
    internal int Cable { get; set; } = 3;
    internal bool SerialConsole { get; set; }
    internal bool SerialPty { get; set; }
    internal bool RollbackEnabled { get; set; }
}
