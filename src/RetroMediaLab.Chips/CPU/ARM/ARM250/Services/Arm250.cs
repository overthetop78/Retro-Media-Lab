using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Interfaces;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;
using RetroMediaLab.Chips.IO.Acorn.Archimedes.IOC.Services;
using RetroMediaLab.Chips.Memory.Acorn.Archimedes.MEMC.Services;
using RetroMediaLab.Chips.Video.Acorn.Archimedes.VIDC.Services;
using C = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250Constants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

/// <summary>ARM2as, MEMC1a, VIDC1a and IOC integrated in the ARM250.
/// The motherboard supplies external bus transactions and their timing.</summary>
public sealed partial class Arm250 : IDisposable
{
    private readonly ReadOnlyMemory<byte> _rom;
    public Arm250(IArmBus bus, ReadOnlyMemory<byte> rom, int ramBytes)
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ramBytes, C.MaximumRamBytes);
        _rom = rom;
        Memory = new ArchimedesMemc(ramBytes, rom);
        Ioc = new ArchimedesIoc();
        Video = new ArchimedesVidc();
        Cpu = new CpuArm26(bus, Arm26Model.Arm250);
        Memory.SoundInterruptChanged = active => Ioc.SetIrqB(C.SoundInterrupt, active);
        Video.FlybackChanged = Ioc.SetFlyback;
        Video.VideoFrameStarted = Memory.BeginVideoFrame;
        Video.CursorFrameStarted = Memory.BeginCursorFrame;
    }

    public CpuArm26 Cpu { get; }
    public ArchimedesMemc Memory { get; }
    public ArchimedesIoc Ioc { get; }
    public ArchimedesVidc Video { get; }

    public void Dispose() => Cpu.Dispose();
}
