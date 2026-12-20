using MasterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;
using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Services;
using RetroMediaLab.Emulation.Acorn.Common.Machines.BbcMicro.Constants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;

/// <summary>Câblage CMOS du BBC Master sur le VIA et son bus lent.</summary>
internal sealed partial class MasterClock
{
    private readonly Hd146818 _clock = new(BbcMicroModelConstants.CpuFrequencyHz);
    private readonly Func<long> _referenceClock;
    private byte _portA;
    private byte _portB;
    private byte _latch;
    private bool _enabled;
    internal bool Irq => _clock.Irq;
    internal long? NextClockEvent => _clock.NextClockEvent;
    internal Action<bool>? IrqChanged { set => _clock.IrqChanged = value; }
    internal Action<long?>? NextClockEventChanged { set => _clock.NextClockEventChanged = value; }
    internal void AdvanceTo(long clock) => _clock.AdvanceTo(clock);
    private static ReadOnlySpan<byte> Configuration => [0, 0xfe, 0, 0xeb, 0, 0xc9, 0xff, 0xff, 0x12, 0, 0x17, 0xc8, 0x1e, 5, 0, 0x35, 0xa6];
    internal MasterClock(byte station = 0, byte filingSystem = 9, Func<long>? referenceClock = null)
    {
        _referenceClock = referenceClock ?? (() => 0);
        _clock.SetPowerSense(true);
        _clock.ConfigureOscillator(MasterConstants.CmosOscillatorSelection);
        _clock.TwentyFourHourClock = true;
        var registers = _clock.Export();
        Configuration.CopyTo(registers.AsSpan(Hd146818.NonvolatileRamStart));
        registers[Hd146818.NonvolatileRamStart] = station;
        registers[Hd146818.NonvolatileRamStart + 5] = (byte)(0xc0 | filingSystem);
        _clock.Import(registers);
        _clock.SetCalendar(DateTime.Now);
    }
    internal void Address(byte portB, byte portA)
    {
        Synchronize();
        _portA = portA;
        _portB = portB;
        _enabled = (portB & MasterConstants.CmosEnable) != 0;
        DriveBus();
    }
    internal void Update(byte latch, byte portA)
    {
        Synchronize();
        _portA = portA;
        _latch = latch;
        DriveBus();
    }
    private void DriveBus() => _clock.SetBus(_portA, _enabled, (_portB & MasterConstants.CmosAddressStrobe) != 0,
        (_latch & MasterConstants.CmosDataStrobe) != 0, (_latch & MasterConstants.CmosRead) != 0);
    internal byte ReadBus() => _clock.DrivingDataBus ? _clock.DataBus : byte.MaxValue;
    internal byte ReadRegister(int address) { Synchronize(); return _clock.ReadRegister(address); }
    internal void WriteRegister(int address, byte value) { Synchronize(); _clock.WriteRegister(address, value); }
    internal byte[] Export() { Synchronize(); return _clock.Export(); }
    internal void Import(ReadOnlySpan<byte> bytes)
    {
        Synchronize();
        _clock.Import(bytes);
        // The battery-backed clock is seeded by its owner, never by the reusable chip.
        // Older CMOS files contain configuration, not a timestamp of when the machine was stopped.
        _clock.ConfigureOscillator(MasterConstants.CmosOscillatorSelection);
        _clock.SetCalendar(DateTime.Now);
    }

    private void Synchronize() => _clock.AdvanceTo(_referenceClock());

}
