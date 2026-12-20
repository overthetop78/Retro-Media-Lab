using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Interfaces;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces;
using Arm250Constants = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250Constants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

/// <summary>ARM2as, MEMC1a, VIDC1a and IOC integrated in the ARM250.
/// The motherboard supplies external bus transactions and their timing.</summary>
public sealed partial class Arm250 : IDisposable, ICpuArm26, IArm250Memory, IArm250Io, IArm250Video
{
    private readonly ReadOnlyMemory<byte> _rom;
    private readonly MemoryController _memory;
    private readonly IoController _ioc;
    private readonly VideoController _video;
    private readonly CpuArm26 _cpu;
    public Arm250(IArmBus bus, ReadOnlyMemory<byte> rom, int ramBytes)
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ramBytes, Arm250Constants.MaximumRamBytes);
        _rom = rom;
        _memory = new MemoryController(ramBytes, rom);
        _ioc = new IoController();
        _video = new VideoController();
        _cpu = new CpuArm26(bus, Arm26Configuration.Arm250);
        _memory.SoundInterruptChanged = active => _ioc.SetIrqB(Arm250Constants.SoundInterrupt, active);
        _video.FlybackChanged = _ioc.SetFlyback;
        _video.VideoFrameStarted = _memory.BeginVideoFrame;
        _video.CursorFrameStarted = _memory.BeginCursorFrame;
    }

    public void ReleaseExecutionResources() => _cpu.ReleaseExecutionResources();

    public void Dispose() => _cpu.Dispose();
}
