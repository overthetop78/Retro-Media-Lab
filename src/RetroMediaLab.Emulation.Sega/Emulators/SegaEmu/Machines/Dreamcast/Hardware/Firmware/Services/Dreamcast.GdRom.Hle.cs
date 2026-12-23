using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware.DreamcastGdRomHleContracts;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware.DreamcastGdRomHleConstants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed unsafe partial class DreamcastGdRomHle
{
    private readonly DreamcastEmulator _owner;
    internal DreamcastGdRomHle(DreamcastEmulator owner) => _owner = owner;
    private State _state = new();
    private int _schedulerId = -1;
    private Sh4FirmwareContext Context => _owner.Sh4.FirmwareContext;
    private Sh4FirmwareMemory AddressSpace => Context.AddressSpace;

    private int GetDmaTransferDelay()
    {
        uint length = _state.MultiReadCount * SectorBytes;
        return length > DmaBatchBytes ? DmaBatchDelayCycles : (int)(length * DmaCyclesPerByte);
    }

    private int SchedulerCallback(int tag, int cycles, int jitter, nint argument)
    {
        if (_state.Command != Command.GDCC_DMAREAD || _state.Status != ReturnValue.GDC_BUSY)
            return 0;
        uint sectors = Math.Min(_state.MultiReadCount, DmaSectorBatch);
        ReadSectors(_state.MultiReadOffset, _state.MultiReadSector, sectors, false);
        _state.MultiReadCount -= sectors;
        _state.MultiReadSector += sectors;
        _state.CurrentSector = _state.MultiReadSector;
        _state.MultiReadOffset += sectors * SectorBytes;
        if (_state.MultiReadCount == 0)
        {
            _state.Result[3] = (uint)Wait.GDC_WAIT_INTERNAL;
            _owner.GdRom.HleSectorNumber.Status = GdRom.GD_STANDBY;
            _state.Status = ReturnValue.GDC_COMPLETE;
            _state.DmaTransferEnded = true;
            _owner.Holly.RaiseGdRomDmaInterrupt();
        }
        _state.Result[2] = (_state.MultiReadTotal - _state.MultiReadCount) * SectorBytes;
        return GetDmaTransferDelay();
    }

    internal void Init()
    {
        if (_schedulerId == -1)
            _schedulerId = Context.RegisterTimer(0, SchedulerCallback);
    }

    internal void Serialize(BinaryWriter writer)
    {
        _state.Serialize(writer);
        Context.SerializeTimer(writer, _schedulerId);
    }

    internal void Deserialize(BinaryReader reader)
    {
        _state.Deserialize(reader);
        Context.DeserializeTimer(reader, _schedulerId);
    }

    private void CancelTransferTimer()
    {
        if (_schedulerId != -1)
            Context.RequestTimer(_schedulerId, -1);
    }

    internal void Reset()
    {
        CancelTransferTimer();
        _state = new State();
    }

    internal void Term()
    {
        if (_schedulerId != -1)
            Context.UnregisterTimer(_schedulerId);
        _schedulerId = -1;
    }
}
