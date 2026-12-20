namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal sealed partial class Scd
{
    private int MainCycles { get => _host.MainCycles; set => _host.MainCycles = value; }
    private uint MainRunDeadline { get => _host.MainRunDeadline; set => _host.MainRunDeadline = value; }
    private uint MainSuspensionMask { get => _host.MainSuspensionMask; set => _host.MainSuspensionMask = value; }
    private uint MainPollingProgramCounter { get => _host.MainPollingProgramCounter; set => _host.MainPollingProgramCounter = value; }
    private uint MainPollingDeadline { get => _host.MainPollingDeadline; set => _host.MainPollingDeadline = value; }
    private uint MainPollingFlags { get => _host.MainPollingFlags; set => _host.MainPollingFlags = value; }

    private int SubCycles { get => _cpu.Cycles; set => _cpu.Cycles = value; }
    private uint SubRunDeadline { get => _cpu.RunDeadline; set => _cpu.RunDeadline = value; }
    private uint SubProgramCounter => _cpu.ProgramCounter;
    private uint SubSuspensionMask { get => _cpu.SuspensionMask; set => _cpu.SuspensionMask = value; }
    private uint SubPollingProgramCounter { get => _cpu.PollingProgramCounter; set => _cpu.PollingProgramCounter = value; }
    private uint SubPollingDeadline { get => _cpu.PollingDeadline; set => _cpu.PollingDeadline = value; }
    private uint SubPollingFlags { get => _cpu.PollingFlags; set => _cpu.PollingFlags = value; }
}
