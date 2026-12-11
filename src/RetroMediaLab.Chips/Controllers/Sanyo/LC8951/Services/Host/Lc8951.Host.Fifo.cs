namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    public int CommandCount => _hostState?.CommandCount ?? 0;
    public int StatusCount => _hostState?.StatusCount ?? 0;
    public int StatusCapacity => Profile == Lc8951Profile.Lc89515 ? ExtendedStatusCapacity : LegacyStatusCapacity;
    public bool IntPin => cdc.irq == 0;
    public bool DtenPin => (cdc.ifstat & IfstatData) != 0 || _hostState is { ReadAccepted: true, ReadData: true, LastRead: true };
    public bool StenPin => (cdc.ifstat & IfstatStatus) != 0 || _hostState is { ReadAccepted: true, ReadData: false, LastRead: true };
    public bool EopPin => _hostState is not { ReadAccepted: true, ReadData: true, LastRead: true };
    public byte HostData => _hostState?.Output ?? HostUndrivenData;
    public bool CommandWriteReady => CommandCount < CommandFifoCapacity;
    public bool StatusWriteReady => (cdc.ifctrl & IfctrlStatusOutput) != 0 && StatusCount < StatusCapacity;
    public event Action? HostSignalsChanged;

    public bool WriteHostCommand(byte data)
    {
        HostState host = _hostState ??= new();
        // Sanyo design manual §12.1: a command arriving at an already full FIFO is ignored.
        if (host.CommandCount == host.Commands.Length) return false;
        host.Commands[(host.CommandHead + host.CommandCount++) & CommandFifoMask] = data;
        cdc.ifstat &= IfstatCommandClear;
        if ((cdc.ifctrl & IfctrlCommandBreak) == 0)
        {
            cdc.ifstat |= IfstatCommandBreak;
            cdc.dma_w = cdc.halted_dma_w = null;
            host.StatusCount = host.StatusHead = 0;
            host.StatusTriggered = false;
            host.ReadAccepted = host.LastRead = false;
        }
        RefreshStatusHandshake();
        UpdateHostInterrupt();
        HostSignalsChanged?.Invoke();
        return true;
    }

    private byte ReadCommand()
    {
        if (_hostState is not { CommandCount: > 0 } host) return HostUndrivenData;
        byte result = host.Commands[host.CommandHead];
        host.CommandHead = (host.CommandHead + 1) & CommandFifoMask;
        if (--host.CommandCount == 0) cdc.ifstat |= IfstatCommand;
        UpdateHostInterrupt();
        HostSignalsChanged?.Invoke();
        return result;
    }

    public bool TryWriteStatus(byte data)
    {
        if ((cdc.ifctrl & IfctrlStatusOutput) == 0) return false;
        HostState host = _hostState ??= new();
        // Do not accept a write without FIFO space. No speculative overwrite/overflow flag.
        if (host.StatusCount == StatusCapacity) return false;
        host.Status[(host.StatusHead + host.StatusCount++) % StatusCapacity] = data;
        if ((host.Control2 & Control2StatusControl) == 0) host.StatusTriggered = true;
        RefreshStatusHandshake();
        HostSignalsChanged?.Invoke();
        return true;
    }

    private void WriteControl2(byte data)
    {
        if (Profile != Lc8951Profile.Lc89515) return;
        HostState host = _hostState ??= new();
        host.Control2 = (byte)(data & Control2Mask);
        if ((data & Control2StatusControl) != 0 && (data & Control2StatusTrigger) == 0) host.StatusTriggered = true;
        RefreshStatusHandshake();
        HostSignalsChanged?.Invoke();
    }

    private void RefreshStatusHandshake()
    {
        if (_hostState is not { } host) return;
        bool available = host.StatusCount != 0 && (cdc.ifctrl & IfctrlStatusOutput) != 0 && host.StatusTriggered;
        bool wait = (cdc.ifctrl & IfctrlStatusWait) == 0 && (cdc.ifstat & IfstatData) == 0;
        cdc.ifstat = available && !wait ? (byte)(cdc.ifstat & ~IfstatStatus) : (byte)(cdc.ifstat | IfstatStatus);
        cdc.ifstat = host.StatusCount != 0 ? (byte)(cdc.ifstat & ~IfstatStatusEmpty) : (byte)(cdc.ifstat | IfstatStatusEmpty);
    }

    private void UpdateHostInterrupt()
    {
        byte previous = cdc.irq;
        cdc.irq = (byte)(~cdc.ifstat & cdc.ifctrl & InterruptMask);
        if (previous == 0 && cdc.irq != 0) _bus.RequestInterrupt();
    }

    private byte PrepareBufferControl(byte data)
    {
        if (_hostState is { Control2: var control } host && (control & Control2DeferredStop) != 0
            && (cdc.ctrl[Control0Index] & Control0BufferWrite) != 0 && (data & Control0BufferWrite) == 0)
        {
            host.BufferStopPending = true;
            return (byte)(data | Control0BufferWrite);
        }
        if (_hostState is { } current && (data & Control0BufferWrite) != 0) current.BufferStopPending = false;
        return data;
    }
}
