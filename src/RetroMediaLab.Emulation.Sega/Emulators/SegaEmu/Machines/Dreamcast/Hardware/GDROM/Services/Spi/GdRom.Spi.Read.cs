using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal sealed unsafe partial class GdRom
{
    private uint GetFad(byte* data, bool msf)
    {
        if (msf)
            return (uint)(data[0] * GdRomMediaConstants.SecondsPerMinute * GdRomMediaConstants.FramesPerSecond + data[1] * GdRomMediaConstants.FramesPerSecond + data[2]);
        return (uint)((data[0] << 16) | (data[1] << 8) | data[2]);
    }

    private void ProcessSpiRead(byte* packet)
    {
        {
            _scanStep = 0;
            _cdda.Status = CddaStatus.NoInfo;
            InvalidateCddaSector();
            ReadBlock read = _packet.ReadBlock;
            uint sectorSize = GdRomMediaConstants.DataSectorSize;
            if (read.Header == 1 && read.Subheader == 1 && read.Data == 1 && read.ExpectedDataType == 3 && read.Other == 0)
                sectorSize = GdRomMediaConstants.HeaderlessSectorSize;
            else if (read.Other == 1 || read.ExpectedDataType == 1)
                sectorSize = GdRomMediaConstants.RawSectorSize;
            else if (read.Header == 1 || read.Subheader == 1 || read.Other == 1 || read.Data == 0)
            {
                RejectSpiParameter();
                return;
            }
            uint start = GetFad(&packet[2], read.ParameterType != 0);
            uint count = packet[0] == SPI_CD_READ ? (uint)((packet[8] << 16) | (packet[9] << 8) | packet[10]) : (uint)((packet[6] << 8) | packet[7]);
            if (!Media.ContainsSectorRange(start, count))
            {
                bool loaded = Media.IsLoaded();
                SenseKey = loaded ? 5 : 2;
                SenseAsc = loaded ? 0x21 : 0x3A;
                SenseAscq = 0;
                _status.Check = 1;
                SetState(DriveState.ProcessPacketDone);
                return;
            }

            _readParameters.StartSector = start;
            _readParameters.RemainingSectors = count;
            _readParameters.SectorType = sectorSize;
            if (count == 0)
            {
                Dma.Clear();
                Pio.Clear();
                SetState(DriveState.ProcessPacketDone);
                return;
            }
            Debug.WriteLine(string.Format(GdRomDiagnostics.SPICDREADSectorSizeDMA, _readParameters.StartSector, _readParameters.RemainingSectors, _readParameters.SectorType, _features.Dma));
            if (_features.Dma == 1)
            {
                Pio.Clear();
                SetState(DriveState.ReadSectorDma);
            }
            else
            {
                Dma.Clear();
                Pio.PhaseLimit = (ushort)(_byteCount.Full & 0xFFFE);
                SetState(DriveState.ReadSectorPio);
            }

            return;
        }
    }
}
