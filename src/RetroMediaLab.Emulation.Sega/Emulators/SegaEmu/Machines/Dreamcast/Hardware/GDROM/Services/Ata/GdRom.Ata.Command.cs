using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    private static void ProcessAtaCommand()
    {
        _error.Abrt = 0;
        _status.Check = SenseKey is 0 or 0xb or 6 ? 0u : 1u;
        switch ((uint)_ataCommand)
        {
            case ATA_NOP:
                Debug.WriteLine(GdRomDiagnostics.ATANOP);
                _error.Abrt = 1;
                _error.Sense = (uint)SenseKey;
                _status.Bsy = 0;
                _status.Check = 1;
                _status.Drq = 0;
                SetCommandInterrupt(true);
                SetState(DriveState.WaitCmd);
                break;
            case ATA_SOFT_RESET:
                Debug.WriteLine(GdRomDiagnostics.ATASOFTRESET);
                ResetDrive();
                _status.Full = 0;
                _error.Full = 1;
                SenseKey = 0;
                _sectorNumber.Status = GD_PAUSE;
                _interruptReason.Full = 1;
                _byteCount.Low = 0x14;
                _byteCount.High = 0xeb;
                break;
            case ATA_EXEC_DIAG:
                Debug.WriteLine(GdRomDiagnostics.ATAEXECDIAG);
                _error.Full = 1;
                SenseKey = 0;
                _status.Bsy = 0;
                _status.Check = 1;
                SetCommandInterrupt(true);
                SetState(DriveState.WaitCmd);
                break;
            case ATA_SPI_PACKET:
                Debug.WriteLine(GdRomDiagnostics.ATASPIPACKET);
                SetState(DriveState.WaitPacket);
                break;
            case ATA_IDENTIFY_DEV:
                fixed (byte* packet = _packet.Bytes)
                    Debug.WriteLine(string.Format(GdRomDiagnostics.ATAIDENTIFYDEVOffsetLen, packet[2], packet[4]));
                _status.Bsy = 0;
                fixed (ushort* data = ReplyA1)
                    EndSpiPio((byte*)data, 0x50);
                break;
            case ATA_SET_FEATURES:
                Debug.WriteLine(GdRomDiagnostics.ATASETFEATURES);
                _error.Abrt = 0;
                _status.Dsc = 0;
                _status.Df = 0;
                _status.Drq = 0;
                SetCommandInterrupt(true);
                SetState(DriveState.WaitCmd);
                break;
            case ATA_IDENTIFY:
                Debug.WriteLine(GdRomDiagnostics.ATAIDENTIFY);
                _driveSelect = 0xa0;
                _sectorCount.Full = 1;
                _sectorNumber.Full = 1;
                _byteCount.Low = 0x14;
                _byteCount.High = 0xeb;
                _error.Full = 0x4;
                _status.Full = 0;
                _status.Drdy = 1;
                _status.Check = 1;
                SetCommandInterrupt(true);
                SetState(DriveState.WaitCmd);
                break;
            default:
                Trace.TraceWarning(string.Format(GdRomDiagnostics.UnknownATACommand, _ataCommand));
                _error.Abrt = 1;
                _error.Sense = 5;
                _status.Bsy = 0;
                _status.Check = 1;
                SetCommandInterrupt(true);
                SetState(DriveState.WaitCmd);
                break;
        }
    }
}
