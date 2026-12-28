using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Scsi.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using WinchesterDriveConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Constants.WinchesterDriveConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.Services;

/// <summary>Câblage de l'hôte Acorn, du port cible ACB-4000 et des deux mécanismes empruntés.</summary>
internal sealed partial class WinchesterController
{
    private readonly ScsiHostAdapter host = new();
    private readonly Acb4000 target;
    private readonly WinchesterTrackSignals signals;
    private readonly int[] speeds = [WinchesterDriveConstants.NormalSpeedPercent, WinchesterDriveConstants.NormalSpeedPercent];
    private int clockFraction;
    private uint deferredIdleTicks;
    private bool canDeferClock;
    private bool normalSpeedIdle;
    private bool targetOutputsChanged = true;
    private bool initiatorOutputsChanged = true;
    internal long ClockTicks { get; private set; }
    internal long? NextClockEvent => normalSpeedIdle ? null : checked(ClockTicks + 1);

    internal void AdvanceTo(long ticks)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(ticks, ClockTicks);
        while (ClockTicks < ticks)
        {
            if (!normalSpeedIdle)
            {
                Tick();
                continue;
            }
            // Same deferred periods as Tick, without entering the relay at every source cycle.
            var count = (uint)Math.Min(ticks - ClockTicks, WinchesterDriveConstants.MaximumDeferredTicks - deferredIdleTicks);
            deferredIdleTicks += count;
            ClockTicks += count;
            if (deferredIdleTicks == WinchesterDriveConstants.MaximumDeferredTicks) FlushIdleClock();
        }
    }

    internal WinchesterController(Func<int, WinchesterStorage?> storage)
    {
        ArgumentNullException.ThrowIfNull(storage);
        target = new Acb4000(unit => storage(unit), WinchesterDriveConstants.OwnerClock, WinchesterDriveConstants.SequencerClock);
        host.OutputsChanged += () => initiatorOutputsChanged = true;
        target.Bus.OutputsChanged += () => targetOutputsChanged = true;
        signals = new WinchesterTrackSignals(target, storage, WinchesterDriveConstants.OwnerClock);
        Synchronize();
    }

    internal bool Irq => host.Irq;
    internal Action<bool>? IrqChanged { get => host.IrqChanged; set => host.IrqChanged = value; }
    internal bool Busy => target.Bus.Busy;
    internal int Unit => target.Unit;
    internal bool Active(int unit) => target.Unit == unit && (target.ReadGate || target.WriteGate);
    internal bool Writing(int unit) => target.Unit == unit && target.WriteGate;
    internal long SeekCount(int unit) => target.SeekCount(unit);
    internal long ReadBlocks(int unit) => target.ReadBlocks(unit);
    internal long WrittenBlocks(int unit) => target.WrittenBlocks(unit);
    internal void RefreshDrives()
    {
        FlushIdleClock();
        signals.RefreshDrives();
    }

    internal void ConfigureSpeed(int unit, int speedPercent)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)unit, (uint)WinchesterDriveConstants.DriveCount);
        ArgumentOutOfRangeException.ThrowIfNegative(speedPercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(speedPercent, WinchesterDriveConstants.MaximumSpeedPercent);
        FlushIdleClock();
        speeds[unit] = speedPercent;
    }

    internal byte Read(int register)
    {
        FlushIdleClock();
        Synchronize();
        var data = host.Read(register);
        Synchronize();
        return data;
    }

    internal void Write(int register, byte value)
    {
        FlushIdleClock();
        host.Write(register, value);
        Synchronize();
    }

    internal void Tick()
    {
        ClockTicks++;
        if (normalSpeedIdle)
        {
            // La cible ne peut changer de sélection sans accès externe, lequel
            // restitue d'abord ces périodes et invalide cet état de repos.
            if (++deferredIdleTicks == WinchesterDriveConstants.MaximumDeferredTicks) FlushIdleClock();
            return;
        }
        var speed = speeds[target.Unit < WinchesterDriveConstants.DriveCount ? target.Unit : 0];
        if (speed == WinchesterDriveConstants.UnlimitedSpeed)
        {
            // Yield to the machine between bounded batches; this is not a wall-clock speed limit.
            for (var tick = 0; tick < WinchesterDriveConstants.MaximumTicksPerCall; tick++)
            {
                TickHardware();
                if (!target.Bus.Busy || target.Bus.Request) break;
            }
            return;
        }
        clockFraction += speed;
        while (clockFraction >= WinchesterDriveConstants.NormalSpeedPercent)
        {
            clockFraction -= WinchesterDriveConstants.NormalSpeedPercent;
            TickHardware();
        }
    }

    private void TickHardware()
    {
        if (canDeferClock)
        {
            if (++deferredIdleTicks == WinchesterDriveConstants.MaximumDeferredTicks) FlushIdleClock();
            return;
        }
        signals.Tick();
        // Les mutations du port réveillent ce raccordement dans la même phase de fin
        // de tick ; aucune interrogation des autres puces n'est nécessaire entre elles.
        if (targetOutputsChanged) Synchronize();
        canDeferClock = !host.Select && signals.CanAdvanceIdleClock;
        normalSpeedIdle = canDeferClock
            && speeds[target.Unit < WinchesterDriveConstants.DriveCount ? target.Unit : 0] == WinchesterDriveConstants.NormalSpeedPercent;
    }

    private void FlushIdleClock()
    {
        if (deferredIdleTicks != 0)
        {
            signals.AdvanceIdleTicks(deferredIdleTicks);
            deferredIdleTicks = 0;
        }
        canDeferClock = false;
        normalSpeedIdle = false;
    }

    internal void Reset()
    {
        FlushIdleClock();
        host.SetReset(true);
        try { signals.Reset(); }
        finally
        {
            try
            {
                target.Reset();
                clockFraction = 0;
                Synchronize();
            }
            finally
            {
                host.SetReset(false);
                Synchronize();
            }
        }
    }

    private void Synchronize()
    {
        // REQ/BSY can clear ACK/SEL asynchronously. Resolve only notified changes,
        // including those resulting from the preceding propagation, before the next
        // bus access. No controller clock or artificial cycle is inserted here.
        while (initiatorOutputsChanged || targetOutputsChanged)
        {
            if (initiatorOutputsChanged)
            {
                initiatorOutputsChanged = false;
                target.SetInitiator(host.OutputData, host.Select, host.Acknowledge, host.ResetAsserted);
            }
            if (targetOutputsChanged) PublishTarget();
        }
    }

    private void PublishTarget()
    {
        targetOutputsChanged = false;
        var bus = target.Bus;
        var state = ScsiBusSignals.None;
        if (bus.Busy) state |= ScsiBusSignals.Busy;
        if (bus.Request) state |= ScsiBusSignals.Request;
        if (bus.InputOutput) state |= ScsiBusSignals.InputOutput;
        if (bus.ControlData) state |= ScsiBusSignals.ControlData;
        if (bus.Message) state |= ScsiBusSignals.Message;
        host.SetTarget(state, bus.OutputData);
    }
}
