using System.Diagnostics;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware.DreamcastGdRomHleContracts;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware.DreamcastGdRomHleConstants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed unsafe partial class DreamcastGdRomHle
{
    internal void Op()
    {
        Span<uint> r = Context.Registers;
        if (r[6] == SyscallGdRom)
        {
            switch ((EntryPoint)r[7])
            {
                case EntryPoint.GDROM_REQ_CMD:
                    Debug.WriteLine($"{nameof(EntryPoint.GDROM_REQ_CMD)} [{r[4]:X}, {r[5]:X}, {(int)_state.Status}]");
                    if (_state.Status != ReturnValue.GDC_OK)
                    {
                        r[0] = 0;
                    }
                    else
                    {
                        for (uint i = 0; i < CommandWordCount; i++)
                        {
                            try
                            {
                                _state.Params[i] = r[5] == 0 ? 0 : Context.ReadMemory32(r[5] + i * 4);
                            }
                            catch (Exception exception) when (Sh4Machine.IsInstructionException(exception))
                            {
                                _state.Params[i] = 0;
                            }
                        }
                        Array.Clear(_state.Result);
                        if (_state.NextRequestId is uint.MaxValue or 0)
                            _state.NextRequestId = 1;
                        _state.LastRequestId = r[0] = _state.NextRequestId++;
                        _state.Status = ReturnValue.GDC_BUSY;
                        _state.Command = (Command)r[4];
                        _state.MultiReadCount = 0;
                    }
                    break;
                case EntryPoint.GDROM_GET_CMD_STAT:
                    try
                    {
                        Context.WriteMemory32(r[5], _state.Result[0]);
                        Context.WriteMemory32(r[5] + 4, _state.Result[1]);
                        Context.WriteMemory32(r[5] + 8, _state.Result[2]);
                        Context.WriteMemory32(r[5] + 12, _state.Result[3]);
                    }
                    catch (Exception exception) when (Sh4Machine.IsInstructionException(exception))
                    {
                    }
                    if (_state.Status is ReturnValue.GDC_OK or ReturnValue.GDC_BUSY)
                        r[0] = unchecked((uint)_state.Status);
                    else if (r[4] != _state.LastRequestId)
                        r[0] = (uint)ReturnValue.GDC_OK;
                    else
                    {
                        r[0] = _state.Status == ReturnValue.GDC_CONTINUE && _state.Command == Command.GDCC_REQ_PIO_TRANS
                            ? (uint)ReturnValue.GDC_BUSY : unchecked((uint)_state.Status);
                        if (_state.Status == ReturnValue.GDC_CONTINUE && _state.MultiReadCount == 0)
                        {
                            _state.Status = ReturnValue.GDC_COMPLETE;
                            _state.Result[3] = 0;
                        }
                        else if (_state.Status != ReturnValue.GDC_CONTINUE)
                        {
                            _state.Status = ReturnValue.GDC_OK;
                            _state.LastRequestId = uint.MaxValue;
                        }
                    }
                    Debug.WriteLine($"{nameof(EntryPoint.GDROM_GET_CMD_STAT)} [{r[4]:X}, {r[5]:X}, {r[0]:X}, {_state.Result[0]:x}, {_state.Result[1]:x}, {_state.Result[2]:x}, {_state.Result[3]:x}]");
                    break;
                case EntryPoint.GDROM_EXEC_SERVER:
                    Debug.WriteLine(nameof(EntryPoint.GDROM_EXEC_SERVER));
                    if (_state.Status == ReturnValue.GDC_BUSY
                        || (_state.Status == ReturnValue.GDC_CONTINUE && _state.Command == Command.GDCC_REQ_PIO_TRANS))
                        ExecuteCommand(_state.Command);
                    break;
                case EntryPoint.GDROM_INIT_SYSTEM:
                    Debug.WriteLine(nameof(EntryPoint.GDROM_INIT_SYSTEM));
                    Reset();
                    break;
                case EntryPoint.GDROM_RESET:
                    Debug.WriteLine(nameof(EntryPoint.GDROM_RESET));
                    CancelTransferTimer();
                    _state.LastRequestId = uint.MaxValue;
                    _state.Status = ReturnValue.GDC_OK;
                    break;
                case EntryPoint.GDROM_GET_DRV_STAT:
                {
                    DriveStatus status;
                    GdRomDiscType discType;
                    uint sectorStatus = _owner.GdRom.HleSectorNumber.Status;
                    if (sectorStatus == GdRom.GD_BUSY)
                    {
                        status = DriveStatus.GD_STAT_BUSY;
                        discType = 0;
                    }
                    else
                    {
                        discType = _owner.GdRom.Media.GetDiscType();
                        switch (discType)
                        {
                            case GdRomDiscType.Open:
                                status = DriveStatus.GD_STAT_OPEN;
                                discType = 0;
                                break;
                            case GdRomDiscType.NoDisk:
                                status = DriveStatus.GD_STAT_NODISC;
                                discType = 0;
                                break;
                            default:
                                status = _state.Status == ReturnValue.GDC_CONTINUE || sectorStatus == GdRom.GD_PLAY
                                    ? DriveStatus.GD_STAT_PLAY : DriveStatus.GD_STAT_PAUSE;
                                if (_owner.Reios.IpMetadata.IsGdRom())
                                    discType = GdRomDiscType.GdRom;
                                break;
                        }
                    }
                    Context.WriteMemory32(r[4], (uint)status);
                    Context.WriteMemory32(r[4] + 4, (uint)discType);
                    Debug.WriteLine($"{nameof(EntryPoint.GDROM_GET_DRV_STAT)} [{r[4]:X}, {(uint)status:x}, {(uint)discType:x}]");
                    r[0] = (uint)ReturnValue.GDC_OK;
                    break;
                }
                case EntryPoint.GDROM_READ_ABORT:
                    Debug.WriteLine($"{nameof(EntryPoint.GDROM_READ_ABORT)} [{r[4]:x}]");
                    if (r[4] == _state.LastRequestId
                        && _state.Status is ReturnValue.GDC_CONTINUE or ReturnValue.GDC_BUSY or ReturnValue.GDC_COMPLETE)
                    {
                        r[0] = (uint)ReturnValue.GDC_OK;
                        _state.MultiReadCount = 0;
                        _state.TransferEndTime = 0;
                    }
                    else
                        r[0] = unchecked((uint)ReturnValue.GDC_ERR);
                    break;
                case EntryPoint.GDROM_CHANGE_DATA_TYPE:
                    Debug.WriteLine($"{nameof(EntryPoint.GDROM_CHANGE_DATA_TYPE)} [{r[4]:X}]");
                    for (uint i = 0; i < SectorModeWordCount; i++)
                    {
                        uint mode = Context.ReadMemory32(r[4] + (i << 2));
                        Debug.WriteLine($"{mode:X8}");
                    }
                    r[0] = (uint)ReturnValue.GDC_OK;
                    break;
                case EntryPoint.GDROM_G1_DMA_END:
                    Debug.WriteLine($"{nameof(EntryPoint.GDROM_G1_DMA_END)} [{r[4]:x}, {r[5]:x}]");
                    _state.MultiCallback = r[4];
                    _state.MultiCallbackArg = r[5];
                    r[0] = (uint)ReturnValue.GDC_OK;
                    if (_state.MultiCallback != 0 && _state.DmaTransferEnded)
                    {
                        r[4] = _state.MultiCallbackArg;
                        Context.ProgramCounter = _state.MultiCallback;
                        _state.DmaTransferEnded = false;
                    }
                    _owner.Holly.ClearGdRomDmaInterrupt();
                    break;
                case EntryPoint.GDROM_REQ_DMA_TRANS:
                    _state.Params[0] = Context.ReadMemory32(r[5]);
                    _state.Params[1] = Context.ReadMemory32(r[5] + 4);
                    Debug.WriteLine($"{nameof(EntryPoint.GDROM_REQ_DMA_TRANS)} [{r[4]:x}, {_state.Params[0]:x}, {_state.Params[1]:x}]");
                    if (_state.Status != ReturnValue.GDC_CONTINUE || _state.Params[1] > _state.MultiReadCount || _state.Params[1] == 0)
                        r[0] = unchecked((uint)ReturnValue.GDC_ERR);
                    else
                    {
                        r[0] = MultiTransfer(true)
                            ? (uint)ReturnValue.GDC_OK : unchecked((uint)ReturnValue.GDC_ERR);
                    }
                    break;
                case EntryPoint.GDROM_REQ_PIO_TRANS:
                    _state.Params[0] = Context.ReadMemory32(r[5]);
                    _state.Params[1] = Context.ReadMemory32(r[5] + 4);
                    Debug.WriteLine($"{nameof(EntryPoint.GDROM_REQ_PIO_TRANS)} [{r[4]:x}, {_state.Params[0]:x}, {_state.Params[1]:x}]");
                    if (_state.Status != ReturnValue.GDC_CONTINUE || _state.Params[1] > _state.MultiReadCount)
                        r[0] = unchecked((uint)ReturnValue.GDC_ERR);
                    else
                    {
                        _state.Command = Command.GDCC_REQ_PIO_TRANS;
                        r[0] = (uint)ReturnValue.GDC_OK;
                    }
                    break;
                case EntryPoint.GDROM_CHECK_DMA_TRANS:
                {
                    uint lengthAddress = r[5];
                    Debug.WriteLine($"{nameof(EntryPoint.GDROM_CHECK_DMA_TRANS)} [{r[4]:x}, {lengthAddress:x}, {_state.MultiReadCount:x}]");
                    Context.WriteMemory32(lengthAddress, _state.MultiReadCount);
                    r[0] = (uint)(_state.Status == ReturnValue.GDC_CONTINUE ? ReturnValue.GDC_OK : ReturnValue.GDC_BUSY);
                    break;
                }
                case EntryPoint.GDROM_SET_PIO_CALLBACK:
                    Debug.WriteLine($"{nameof(EntryPoint.GDROM_SET_PIO_CALLBACK)} [{r[4]:x}, {r[5]:x}]");
                    _state.MultiCallback = r[4];
                    _state.MultiCallbackArg = r[5];
                    r[0] = (uint)ReturnValue.GDC_OK;
                    break;
                case EntryPoint.GDROM_CHECK_PIO_TRANS:
                {
                    uint lengthAddress = r[5];
                    Debug.WriteLine($"{nameof(EntryPoint.GDROM_CHECK_PIO_TRANS)} [{r[4]:x}, {lengthAddress:x}, {_state.MultiReadCount:x}]");
                    if (_state.Status == ReturnValue.GDC_CONTINUE)
                    {
                        Context.WriteMemory32(lengthAddress, _state.MultiReadCount);
                        r[0] = (uint)ReturnValue.GDC_OK;
                    }
                    else
                        r[0] = unchecked((uint)ReturnValue.GDC_ERR);
                    break;
                }
                default:
                    Debug.WriteLine(ErrorMessages.UnsupportedGdRomOperation($"{nameof(EntryPoint)}:{r[7]:X}"));
                    break;
            }
        }
        else
        {
            switch ((MiscCommand)r[7])
            {
                case MiscCommand.MISC_INIT:
                    Debug.WriteLine(ErrorMessages.UnsupportedGdRomOperation(nameof(MiscCommand.MISC_INIT)));
                    r[0] = (uint)ReturnValue.GDC_OK;
                    break;
                case MiscCommand.MISC_SETVECTOR:
                    Debug.WriteLine(ErrorMessages.UnsupportedGdRomOperation(nameof(MiscCommand.MISC_SETVECTOR)));
                    break;
                default:
                    Debug.WriteLine(ErrorMessages.UnsupportedGdRomOperation($"{nameof(MiscCommand)}:{r[7]:x}"));
                    break;
            }
        }
    }
}
