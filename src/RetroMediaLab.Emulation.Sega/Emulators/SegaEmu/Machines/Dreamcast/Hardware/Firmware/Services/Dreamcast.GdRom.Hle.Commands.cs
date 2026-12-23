using System.Diagnostics;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware.DreamcastGdRomHleContracts;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware.DreamcastGdRomHleConstants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed unsafe partial class DreamcastGdRomHle
{
    private void ExecuteCommand(Command command)
    {
        ref var cdda = ref _owner.GdRom.HleCdda;
        ref var hardware = ref _owner.GdRom.HleHardware;
        switch (command)
        {
            case Command.GDCC_GETTOC:
                Debug.WriteLine(ErrorMessages.UnsupportedGdRomOperation(nameof(Command.GDCC_GETTOC)));
                break;
            case Command.GDCC_GETTOC2:
                ReadToc();
                break;
            case Command.GDCC_REQ_SES:
                Debug.WriteLine($"{ErrorMessages.UnsupportedGdRomOperation(nameof(Command.GDCC_REQ_SES))} [{_state.Params[0]}, {_state.Params[1]}, {_state.Params[2]}, {_state.Params[3]}]");
                break;
            case Command.GDCC_INIT:
                Debug.WriteLine(nameof(Command.GDCC_INIT));
                _state.MultiCallback = 0;
                _state.MultiReadCount = 0;
                cdda.Status = GdRom.CddaStatus.NoInfo;
                break;
            case Command.GDCC_PIOREAD:
                ReadPio();
                _owner.GdRom.HleSectorNumber.Status = GdRom.GD_PAUSE;
                cdda.Status = GdRom.CddaStatus.NoInfo;
                break;
            case Command.GDCC_DMAREAD:
                cdda.Status = GdRom.CddaStatus.NoInfo;
                if (_state.MultiReadCount == 0)
                    ReadDma();
                return;
            case Command.GDCC_PLAY2:
                cdda.StartAddress.Fad = _state.Params[0] & 0xffffff;
                cdda.EndAddress.Fad = _state.Params[1] & 0xffffff;
                cdda.Repeats = _state.Params[2];
                Debug.WriteLine($"{nameof(Command.GDCC_PLAY2)} [{cdda.StartAddress.Fad}, {cdda.EndAddress.Fad}, {cdda.Repeats}]");
                cdda.Status = GdRom.CddaStatus.Playing;
                cdda.CurrentAddress.Fad = cdda.StartAddress.Fad;
                _owner.GdRom.HleSectorNumber.Status = GdRom.GD_PLAY;
                break;
            case Command.GDCC_RELEASE:
                Debug.WriteLine(nameof(Command.GDCC_RELEASE));
                if (cdda.Status == GdRom.CddaStatus.Paused)
                    cdda.Status = GdRom.CddaStatus.Playing;
                _owner.GdRom.HleSectorNumber.Status = GdRom.GD_PLAY;
                break;
            case Command.GDCC_STOP:
                Debug.WriteLine(nameof(Command.GDCC_STOP));
                cdda.Status = GdRom.CddaStatus.NoInfo;
                _owner.GdRom.HleSectorNumber.Status = GdRom.GD_STANDBY;
                break;
            case Command.GDCC_SEEK:
                Debug.WriteLine(nameof(Command.GDCC_SEEK));
                cdda.CurrentAddress.Fad = cdda.StartAddress.Fad = _state.Params[0] & 0xffffff;
                cdda.Status = GdRom.CddaStatus.Paused;
                _owner.GdRom.HleSectorNumber.Status = GdRom.GD_PAUSE;
                break;
            case Command.GDCC_PLAY:
                if (_owner.GdRom.Media.GetDiscType() is not (GdRomDiscType.Open or GdRomDiscType.NoDisk))
                {
                    uint firstTrack = _state.Params[0];
                    uint lastTrack = _state.Params[1];
                    cdda.Repeats = _state.Params[2];
                    uint start = cdda.StartAddress.Fad;
                    uint end = cdda.EndAddress.Fad;
                    if (firstTrack == lastTrack)
                        _owner.GdRom.Media.GetTrack(firstTrack, ref start, ref end);
                    else
                    {
                        uint unused = 0;
                        _owner.GdRom.Media.GetTrack(firstTrack, ref start, ref unused);
                        _owner.GdRom.Media.GetTrack(lastTrack, ref unused, ref end);
                    }
                    cdda.StartAddress.Fad = start;
                    cdda.EndAddress.Fad = end;
                    Debug.WriteLine($"{nameof(Command.GDCC_PLAY)} [{firstTrack:x}, {lastTrack:x}, {cdda.Repeats:x}, {start:x}, {end:x}]");
                    cdda.Status = GdRom.CddaStatus.Playing;
                    cdda.CurrentAddress.Fad = cdda.StartAddress.Fad;
                    _owner.GdRom.HleSectorNumber.Status = GdRom.GD_PLAY;
                }
                else
                {
                    _state.Status = ReturnValue.GDC_ERR;
                    cdda.Status = GdRom.CddaStatus.NoInfo;
                    _owner.GdRom.HleSectorNumber.Status = GdRom.GD_STANDBY;
                }
                break;
            case Command.GDCC_PAUSE:
                Debug.WriteLine(nameof(Command.GDCC_PAUSE));
                if (cdda.Status == GdRom.CddaStatus.Playing)
                    cdda.Status = GdRom.CddaStatus.Paused;
                _owner.GdRom.HleSectorNumber.Status = GdRom.GD_PAUSE;
                break;
            case Command.GDCC_DMA_READ_REQ:
            {
                uint sector = _state.Params[0] & 0xffffff;
                uint count = _state.Params[1];
                if (!ValidateSectorCount(count))
                    return;
                Debug.WriteLine($"{nameof(Command.GDCC_DMA_READ_REQ)} [{sector}, {count}]");
                _state.Status = ReturnValue.GDC_CONTINUE;
                _state.MultiReadSector = sector;
                _state.MultiReadCount = count * SectorBytes;
                _state.MultiReadTotal = _state.MultiReadCount;
                _state.MultiReadOffset = 0;
                _state.Result[2] = SectorBytes;
                _state.Result[3] = (uint)(count > 0 ? Wait.GDC_WAIT_IRQ : Wait.GDC_WAIT_INTERNAL);
                break;
            }
            case Command.GDCC_GETSCD:
                GetSubcode();
                break;
            case Command.GDCC_REQ_MODE:
            {
                uint destination = _state.Params[0];
                Debug.WriteLine($"{nameof(Command.GDCC_REQ_MODE)} [{destination:x}]");
                Context.WriteMemory32(destination, hardware.Speed);
                Context.WriteMemory32(destination + 4, (uint)((hardware.StandbyHigh << 8) | hardware.StandbyLow));
                Context.WriteMemory32(destination + 8, (uint)(hardware.ReadFlags & GdRom.ReadFlagsMask));
                Context.WriteMemory32(destination + 12, hardware.ReadRetry);
                _state.Result[2] = 0xa;
                break;
            }
            case Command.GDCC_SET_MODE:
            {
                uint speed = _state.Params[0];
                uint standby = _state.Params[1];
                uint readFlags = _state.Params[2];
                uint readRetry = _state.Params[3];
                Debug.WriteLine($"{nameof(Command.GDCC_SET_MODE)} [{speed:x}, {standby:x}, {readFlags:x}, {readRetry:x}]");
                hardware.Speed = (byte)speed;
                hardware.StandbyHigh = (byte)((standby & 0xff00) >> 8);
                hardware.StandbyLow = (byte)(standby & 0xff);
                hardware.ReadFlags = (byte)readFlags;
                hardware.ReadRetry = (byte)readRetry;
                _state.Result[2] = 0xa;
                break;
            }
            case Command.GDCC_GET_VERSION:
            {
                uint destination = _state.Params[0];
                Debug.WriteLine($"{nameof(Command.GDCC_GET_VERSION)} [{destination:x}]");
                ReadOnlySpan<byte> version = VersionData;
                foreach (byte value in version)
                    Context.WriteMemory8(destination++, value);
                break;
            }
            case Command.GDCC_REQ_STAT:
            {
                uint dst0 = _state.Params[0];
                uint dst1 = _state.Params[1];
                uint dst2 = _state.Params[2];
                uint dst3 = _state.Params[3];
                Debug.WriteLine($"{nameof(Command.GDCC_REQ_STAT)} [{dst0:x8}, {dst1:x8}, {dst2:x8}, {dst3:x8}]");
                Context.WriteMemory32(dst0, (cdda.Repeats << 8) |
                    (_owner.GdRom.HleSectorNumber.Status == GdRom.GD_STANDBY ? GdRom.GD_PAUSE : _owner.GdRom.HleSectorNumber.Status));
                uint fad = cdda.Status is GdRom.CddaStatus.Paused or GdRom.CddaStatus.Playing
                    ? cdda.CurrentAddress.Fad : _state.CurrentSector;
                uint track = _owner.GdRom.Media.GetTrackNumber(fad, out _);
                Context.WriteMemory32(dst1, track);
                _owner.GdRom.Media.GetTrackAdrAndControl(track, out byte adr, out byte control);
                uint output = ((uint)adr << 28) | ((uint)control << 24) | (fad & 0xffffff);
                Context.WriteMemory32(dst2, output);
                Context.WriteMemory32(dst3, 1);
                _state.Result[2] = 0xa;
                break;
            }
            case Command.GDCC_MULTI_DMAREAD:
            case Command.GDCC_MULTI_PIOREAD:
            {
                uint sector = _state.Params[0] & 0xffffff;
                uint count = _state.Params[1];
                if (!ValidateSectorCount(count))
                    return;
                bool dma = command == Command.GDCC_MULTI_DMAREAD;
                Debug.WriteLine($"{(dma ? nameof(Command.GDCC_MULTI_DMAREAD) : nameof(Command.GDCC_MULTI_PIOREAD))} [{sector}, {count}, {_state.Params[2]}]");
                _state.Status = ReturnValue.GDC_CONTINUE;
                _state.MultiReadSector = sector;
                _state.MultiReadCount = count * SectorBytes;
                _state.MultiReadTotal = _state.MultiReadCount;
                _state.MultiReadOffset = 0;
                _state.Result[2] = 0;
                _state.Result[3] = 0;
                break;
            }
            case Command.GDCC_REQ_DMA_TRANS:
            case Command.GDCC_REQ_PIO_TRANS:
            {
                uint destination = _state.Params[0];
                uint size = _state.Params[1];
                bool dma = command == Command.GDCC_REQ_DMA_TRANS;
                Debug.WriteLine($"{(dma ? nameof(Command.GDCC_REQ_DMA_TRANS) : nameof(Command.GDCC_REQ_PIO_TRANS))} [{destination:x}, {size:x}]");
                MultiTransfer(dma);
                break;
            }
            default:
                Debug.WriteLine(ErrorMessages.UnsupportedGdRomOperation($"{nameof(Command)}:{(uint)command:X}"));
                break;
        }
        if (_state.Status == ReturnValue.GDC_BUSY)
            _state.Status = ReturnValue.GDC_COMPLETE;
        _state.Command = Command.GDCC_NONE;
    }
}
