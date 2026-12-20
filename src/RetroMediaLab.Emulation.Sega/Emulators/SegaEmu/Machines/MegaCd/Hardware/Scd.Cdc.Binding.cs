using Cdc = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants.MegaCdCdcConstants;
using RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;

internal sealed partial class Scd
{
    private readonly Action<uint>?[] _cdcTransfers;
    private byte _cdcAddressMask;
    private byte cdc_ar_mask => _cdcAddressMask;
    internal Action<uint> ProgramDmaCallback => _cdcTransfers[Cdc.RouteProgram]!;
    internal Action<uint> WordRam2MDmaCallback => _cdcTransfers[Cdc.RouteWord2M]!;
    private Action<uint> word_ram_2M_dma_callback => _cdcTransfers[Cdc.RouteWord2M]!;

    int ILc8951Bus.CurrentCycle => SubCycles;
    int ILc8951Bus.ClockFrequency => (int)MasterClock;
    void ILc8951Bus.ReadSector(Span<byte> destination, Span<byte> subheader) => _cdd.ReadData(destination, subheader);
    bool ILc8951Bus.ReadRawSector(Memory<byte> destination) => _cdd.ReadRaw(destination);

    void ILc8951Bus.RequestInterrupt()
    {
        if ((_mce.Registers[Cdc.InterruptMaskRegister].Low & Cdc.Interrupt) == 0) return;
        _mce.PendingInterrupts |= Cdc.Interrupt;
        s68k_update_irq((uint)((_mce.PendingInterrupts & _mce.Registers[Cdc.InterruptMaskRegister].Low) >> 1));
    }

    void ILc8951Bus.ResetHostInterface()
    {
        _mce.Registers[Cdc.ControlRegister].Low = 0;
        if ((_mce.PendingInterrupts & Cdc.Interrupt) == 0) return;
        _mce.PendingInterrupts &= Cdc.InterruptClear;
        s68k_update_irq((uint)((_mce.PendingInterrupts & _mce.Registers[Cdc.InterruptMaskRegister].Low) >> 1));
    }

    void ILc8951Bus.CompleteTransfer(int cycle, bool dma)
    {
        ref var control = ref _mce.Registers[Cdc.ControlRegister];
        control.High = dma ? (byte)((control.High & Cdc.DestinationMask) | Cdc.TransferComplete) : (byte)(control.High | Cdc.TransferComplete);
        if (!dma || (SubSuspensionMask & Cdc.DmaStopped) == 0) return;
        if (SubCycles < cycle) SubCycles = cycle;
        SubSuspensionMask = 0;
    }

    void ILc8951Bus.StartTransfer(bool restarted)
    {
        ref var control = ref _mce.Registers[Cdc.ControlRegister];
        if (restarted) control.High &= Cdc.DestinationMask;
        switch (control.High & Cdc.DestinationMask)
        {
            case Cdc.MainCpuDestination:
            case Cdc.SubCpuDestination:
                _mce.Registers[Cdc.HostDataRegister].Word = _cdc.PeekTransferWord();
                control.High |= Cdc.DataReady;
                _cdc.AdvanceTransferWord();
                break;
            case Cdc.PcmDestination:
                _cdc.ActiveDma = _cdcTransfers[Cdc.RoutePcm];
                break;
            case Cdc.ProgramDestination:
                if ((_mce.Registers[Cdc.ResetRegister].Low & Cdc.ProgramRamHeld) != 0) _cdc.HaltedDma = _cdcTransfers[Cdc.RouteProgram];
                else _cdc.ActiveDma = _cdcTransfers[Cdc.RouteProgram];
                break;
            case Cdc.WordDestination:
                if ((_mce.Registers[Cdc.RamControlRegister].Low & Cdc.SplitWordRam) != 0)
                    _cdc.ActiveDma = _cdcTransfers[(_mce.Registers[Cdc.RamControlRegister].Low & Cdc.WordRamOwnerOrBank) != 0 ? Cdc.RouteWord0 : Cdc.RouteWord1];
                else if ((_mce.Registers[Cdc.RamControlRegister].Low & Cdc.WordRamOwnerOrBank) != 0)
                    _cdc.HaltedDma = _cdcTransfers[Cdc.RouteWord2M];
                else
                    _cdc.ActiveDma = _cdcTransfers[Cdc.RouteWord2M];
                break;
        }
    }

    byte ILc8951Bus.CaptureTransfer(Action<uint>? active, Action<uint>? suspended)
    {
        if (active is not null)
            for (byte i = Cdc.RoutePcm; i < _cdcTransfers.Length; i++)
                if (active == _cdcTransfers[i]) return i;
        return suspended == _cdcTransfers[Cdc.RouteProgram] ? Cdc.RouteSuspendedProgram : suspended == _cdcTransfers[Cdc.RouteWord2M] ? Cdc.RouteSuspendedWord2M : Cdc.RouteNone;
    }

    void ILc8951Bus.RestoreTransfer(byte index, out Action<uint>? active, out Action<uint>? suspended)
    {
        active = index is >= Cdc.RoutePcm and <= Cdc.RouteWord2M ? _cdcTransfers[index] : null;
        suspended = index == Cdc.RouteSuspendedProgram ? _cdcTransfers[Cdc.RouteProgram] : index == Cdc.RouteSuspendedWord2M ? _cdcTransfers[Cdc.RouteWord2M] : null;
    }

    private void cdc_init()
    {
        _cdcAddressMask = hardware_type is Cdc.ExtendedBiosType0 or Cdc.ExtendedBiosType1
            ? Cdc.ExtendedAddressMask : Cdc.StandardAddressMask;
        _cdc.Initialize();
    }

    private byte cdc_reg_r()
    {
        byte data = _cdc.ReadRegister(_mce.Registers[Cdc.ControlRegister].Low);
        AdvanceCdcAddress();
        return data;
    }

    private void cdc_reg_w(byte data)
    {
        _cdc.WriteRegister(_mce.Registers[Cdc.ControlRegister].Low, data);
        AdvanceCdcAddress();
    }

    private void AdvanceCdcAddress()
    {
        ref var address = ref _mce.Registers[Cdc.ControlRegister];
        if (address.Low != 0) address.Low = (byte)((address.Low + 1) & _cdcAddressMask);
    }

    private ushort cdc_host_r(byte access)
    {
        ushort data = _mce.Registers[Cdc.HostDataRegister].Word;
        ref var control = ref _mce.Registers[Cdc.ControlRegister];
        if ((control.High & Cdc.HostAccessMask) != access) return data;
        if ((control.High & Cdc.TransferComplete) != 0)
            control.High &= Cdc.DataReadyClear;
        else
        {
            _mce.Registers[Cdc.HostDataRegister].Word = _cdc.PeekTransferWord();
            _cdc.AdvanceTransferWord();
        }
        return data;
    }

    internal ushort ReadCdcHost(byte access) => cdc_host_r(access);
}
