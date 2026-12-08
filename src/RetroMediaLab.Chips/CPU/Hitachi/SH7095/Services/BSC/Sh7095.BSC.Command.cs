using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Models;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void BeginMemoryCommand(Sh7095BusCycleType type, byte areas, uint address)
    {
        int area = (areas & 4) != 0 ? 2 : 3;
        ushort bcr1 = (ushort)Io32(0x1e0), mcr = (ushort)Io32(0x1ec);
        _busTransaction = new()
        {
            Phase = Sh7095BscPhase.AwaitingBus, Type = type, CommandAreas = areas, Area = (byte)area,
            Address = address, Width = (byte)((mcr & 0x40) != 0 ? 4 : 2),
            Memory = DecodeBusMemory(area, bcr1), Bcr1 = bcr1, Wcr = (ushort)Io32(0x1e8), Mcr = mcr,
            StartedAt = Ticks, NextEvent = Ticks
        };
        SchedulePeripheralEvent();
    }

    private void StartMemoryCommand()
    {
        ref var t = ref _busTransaction;
        if (!t.CommandStarted)
        {
            t.CommandStarted = true;
            if (t.Type == Sh7095BusCycleType.Refresh) _refreshPending = false;
        }
        if (t.Type == Sh7095BusCycleType.SelfRefreshExit)
        {
            t.BeatStartedAt = Ticks; t.Phase = Sh7095BscPhase.Refreshing; t.NextEvent = Ticks + 1; return;
        }
        ulong ready = _dramReady;
        if (t.Memory == Sh7095BscMemory.Sdram)
        {
            ready = Ticks;
            for (int i = 0; i < 4; i++)
                if ((t.CommandAreas & (1 << (i / 2 + 2))) != 0)
                    ready = Math.Max(ready, Math.Max(_sdramReady[i], _sdramPrechargeAfter[i]));
        }
        if (ready > Ticks) { t.Phase = Sh7095BscPhase.Precharge; t.NextEvent = ready; return; }
        if (t.Memory == Sh7095BscMemory.Sdram)
        {
            for (int i = 0; i < 4; i++)
                if ((t.CommandAreas & (1 << (i / 2 + 2))) != 0) _sdramOpen &= (byte)~(1 << i);
        }
        else _dramOpen = false;
        t.Phase = Sh7095BscPhase.CommandPrecharge; t.NextEvent = Ticks + (uint)MemoryPrechargeClocks(t.Mcr);
    }

    private void IssueMemoryCommand()
    {
        _busTransaction.BeatStartedAt = Ticks;
        _busTransaction.Phase = Sh7095BscPhase.Refreshing;
        _busTransaction.NextEvent = Ticks + 1; // Trr or Tmw command state.
    }

    private void CompleteMemoryCommand()
    {
        ref var t = ref _busTransaction;
        bool modeSet = t.Type == Sh7095BusCycleType.SdramModeSet;
        uint address = modeSet ? 0xffff8000u + t.Address : (uint)t.Area << 25;
        uint data = modeSet ? t.Address >> (t.Width == 4 ? 2 : 1) : 0;
        Sh7095BusCycle cycle = new(address, t.Width, t.Type, data, t.BeatStartedAt, 0, t.CommandAreas);
        uint generation = _signalGeneration;
        _physicalBus!.Transfer(in cycle);
        if (generation != _signalGeneration) return;
        int hold = 0;
        if (t.Type == Sh7095BusCycleType.Refresh)
            hold = MemoryRefreshHoldClocks(t.Mcr) + (t.Memory == Sh7095BscMemory.Sdram ? 2 : 1);
        else if (t.Type == Sh7095BusCycleType.SelfRefreshEnter) _selfRefreshAreas |= t.CommandAreas;
        else if (t.Type == Sh7095BusCycleType.SelfRefreshExit)
        {
            _selfRefreshAreas &= (byte)~t.CommandAreas;
            hold = t.Memory == Sh7095BscMemory.Sdram ? MemoryRefreshHoldClocks(t.Mcr)
                : MemoryPrechargeClocks(t.Mcr) + MemoryRefreshHoldClocks(t.Mcr) + 1;
        }
        if (t.Memory == Sh7095BscMemory.Sdram)
        {
            ulong ready = Ticks + (uint)hold;
            for (int i = 0; i < 4; i++)
                if ((t.CommandAreas & (1 << (i / 2 + 2))) != 0) _sdramReady[i] = Math.Max(_sdramReady[i], ready);
        }
        else _dramReady = Math.Max(_dramReady, Ticks + (uint)hold);
        if (hold == 0) FinishPhysicalBusTransfer();
        else
        {
            // Refresh recovery occupies the controller; a new request remains pending until it ends.
            t.Phase = Sh7095BscPhase.Completing;
            t.NextEvent = Ticks + (uint)hold;
        }
    }

    private void WriteSdramMode(uint address)
    {
        uint generation = _signalGeneration;
        bool resume = _resumePhysicalTransfer && _busTransaction.Type == Sh7095BusCycleType.SdramModeSet
            && _busTransaction.Address == address - 0xffff8000u;
        try
        {
            if (resume) _resumePhysicalTransfer = false;
            else
            {
                WaitForPhysicalBusIdle(generation);
                byte areas = RefreshAreas((ushort)Io32(0x1e0), true);
                if (areas == 0 || DecodeBusMemory((areas & 4) != 0 ? 2 : 3, (ushort)Io32(0x1e0)) != Sh7095BscMemory.Sdram)
                    throw new InvalidOperationException("Configure SDRAM before issuing its mode-register write.");
                _physicalReplyPending = true;
                BeginMemoryCommand(Sh7095BusCycleType.SdramModeSet, areas, address - 0xffff8000u);
            }
            while (_busTransaction.Phase != Sh7095BscPhase.Idle) AdvanceToPhysicalBusEvent(generation);
        }
        finally
        {
            if (generation == _signalGeneration) { _physicalReplyPending = false; SchedulePeripheralEvent(); }
        }
    }
}
