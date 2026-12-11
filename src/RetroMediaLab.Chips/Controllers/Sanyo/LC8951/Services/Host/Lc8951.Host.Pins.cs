namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    public void SetHostEnable(bool high) => (_hostState ??= new()).EnableHigh = high;

    public void SetHostWrite(bool high, bool commandSelected, byte data)
    {
        HostState host = _hostState ??= new();
        if (host.WriteHigh == high) return;
        host.WriteHigh = high;
        if (!high && !host.EnableHigh && commandSelected) WriteHostCommand(data);
    }

    public void SetHostRead(bool high, bool dataSelected)
    {
        HostState host = _hostState ??= new();
        if (host.ReadHigh == high) return;
        host.ReadHigh = high;
        host.DataSelected = dataSelected;
        if (!high)
        {
            host.ReadAccepted = false;
            host.ReadData = dataSelected;
            host.LastRead = false;
            if (host.EnableHigh) return;
            if (dataSelected)
            {
                if (DtenPin || (cdc.ifctrl & IfctrlDataOutput) == 0 || ((cdc.ifctrl & IfctrlDataWait) == 0 && !StenPin)) return;
                host.Output = cdc.ram[cdc.dac.Word & BufferAddressMask];
                host.LastRead = cdc.dbc.Word == 0;
            }
            else
            {
                if (StenPin || host.StatusCount == 0) return;
                host.Output = host.Status[host.StatusHead];
                host.LastRead = host.StatusCount == 1;
                host.StatusHead = (host.StatusHead + 1) % StatusCapacity;
                if (--host.StatusCount == 0) cdc.ifstat |= IfstatStatusEmpty;
            }
            host.ReadAccepted = true;
        }
        else if (host.ReadAccepted)
        {
            if (host.ReadData)
            {
                unchecked { cdc.dac.Word++; cdc.dbc.Word--; }
                if (host.LastRead)
                {
                    cdc.dbc.Word = ExhaustedByteCount;
                    CompleteDataTransfer();
                    _bus.CompleteTransfer(cdc.cycles[DmaCycleIndex], false);
                }
            }
            else
            {
                if (host.StatusCount == 0)
                {
                    host.StatusTriggered = false;
                    host.Control2 &= Control2StatusTriggerClear;
                }
            }
            host.ReadAccepted = host.LastRead = false;
            RefreshStatusHandshake();
        }
        HostSignalsChanged?.Invoke();
    }

    public bool TryReadHostStatus(out byte data) => TryReadHost(false, out data);
    public bool TryReadHostData(out byte data) => TryReadHost(true, out data);

    private bool TryReadHost(bool dataSelected, out byte data)
    {
        HostState host = _hostState ??= new();
        bool enable = host.EnableHigh;
        try
        {
            host.EnableHigh = false;
            SetHostRead(false, dataSelected);
            data = host.Output;
            bool accepted = host.ReadAccepted;
            SetHostRead(true, dataSelected);
            return accepted;
        }
        finally { host.EnableHigh = enable; }
    }
}
