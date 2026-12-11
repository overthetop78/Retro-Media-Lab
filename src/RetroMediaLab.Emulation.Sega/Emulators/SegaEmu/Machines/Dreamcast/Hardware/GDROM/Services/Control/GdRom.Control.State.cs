using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    private static void Verify(bool condition)
    {
        if (!condition)
            throw new InvalidOperationException(GdRomDiagnostics.InvalidInternalState);
    }

    private static void SetState(DriveState state)
    {
        DriveState previous = _state;
        _state = state;
        switch (state)
        {
            case DriveState.WaitCmd:
                _status.Drdy = 1;
                _status.Bsy = 0;
                break;
            case DriveState.ProcessAta:
                _status.Drdy = 0;
                _status.Bsy = 1;
                ProcessAtaCommand();
                break;
            case DriveState.WaitPacket:
                Pio.PhaseLimit = 0;
                Verify(previous == DriveState.ProcessAta);
                _packet.Index = 0;
                _interruptReason.CoD = 1;
                _status.Bsy = 0;
                _interruptReason.Io = 0;
                _status.Drq = 1;
                break;
            case DriveState.ProcessPacket:
                Verify(previous == DriveState.WaitPacket);
                _status.Drq = 0;
                _status.Bsy = 1;
                ProcessSpiCommand();
                break;
            case DriveState.PioGetData:
            case DriveState.PioSendData:
                _byteCount.Full = (ushort)(Pio.PhaseLimit == 0 ? Pio.RemainingBytes : Math.Min(Pio.RemainingBytes, Pio.PhaseLimit));
                _interruptReason.Io = state == DriveState.PioSendData ? 1u : 0u;
                _interruptReason.CoD = 0;
                _status.Drq = 1;
                _status.Bsy = 0;
                SetCommandInterrupt(true);
                break;
            case DriveState.ReadSectorPio:
            {
                _status.Bsy = 1;
                uint count = _readParameters.RemainingSectors;
                DriveState nextState = DriveState.PioEnd;
                uint maxSectors = (PioBuffer.Capacity - 1) / _readParameters.SectorType;
                if (count > maxSectors)
                {
                    count = maxSectors;
                    nextState = DriveState.ReadSectorPio;
                }

                fixed (ushort* buffer = Pio.Fill(count * _readParameters.SectorType))
                    GdRom.Media.ReadSector((byte*)buffer, _readParameters.StartSector, count, _readParameters.SectorType);
                _readParameters.StartSector += count;
                _readParameters.RemainingSectors -= count;
                EndSpiPio(null, 0, nextState);
                break;
            }

            case DriveState.ReadSectorDma:
                Dma.Clear();
                Dma.Fill(ref _readParameters);
                break;
            case DriveState.PioEnd:
                _status.Drq = 0;
                SetState(DriveState.ProcessPacketDone);
                break;
            case DriveState.ProcessPacketDone:
                _status.Drdy = 1;
                _interruptReason.CoD = 1;
                _interruptReason.Io = 1;
                _status.Drq = 0;
                _status.Bsy = 0;
                SetCommandInterrupt(true);
                SetState(DriveState.WaitCmd);
                break;
            case DriveState.ProcessSetMode:
                MemoryMarshal.AsBytes(Pio.Data)[..(int)Pio.Size].CopyTo(MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref _hardware, 1))[(int)_setModeOffset..]);
                SetState(DriveState.PioEnd);
                break;
            default:
                throw new InvalidOperationException(GdRomDiagnostics.UnhandledGDROMState);
        }
    }

    internal static void SetDisc()
    {
        _openRequested = false;
        _scanStep = 0;
        _cdda.Status = CddaStatus.NoInfo;
        InvalidateCddaSector();
        GdRomDiscType disc = GdRom.Media.GetDiscType();
        switch (disc)
        {
            case GdRomDiscType.NoDisk:
                _sectorNumber.Status = GD_NODISC;
                break;
            case GdRomDiscType.Open:
                _sectorNumber.Status = GD_OPEN;
                _status.Drdy = 1;
                break;
            default:
                _sectorNumber.Status = _sectorNumber.Status == GD_BUSY ? GD_PAUSE : GD_STANDBY;
                break;
        }

        _discType = disc;
        _sectorNumber.DiscFormat = (uint)_discType >> 4;
    }

    internal static void SetDiscSwapBusy()
    {
        SenseAsc = 4;
        SenseAscq = 1;
        SenseKey = 2;
        _sectorNumber.Status = GD_BUSY;
    }

    private static void DiscChange()
    {
        SetDisc();
        _readParameters = default;
        _setModeOffset = 0;
        _packet = default;
        Dma.Clear();
        Pio.Clear();
        _ataCommand = 0;
        _cdda = new Cdda
        {
            Status = CddaStatus.NoInfo,
            Repeats = 0
        };
        InvalidateCddaSector();
    }
}
