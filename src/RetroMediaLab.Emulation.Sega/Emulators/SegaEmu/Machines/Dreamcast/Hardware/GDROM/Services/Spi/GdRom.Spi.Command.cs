using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    private static void ProcessSpiCommand()
    {
        Debug.WriteLine(string.Format(GdRomDiagnostics.Sense, SenseAsc, SenseAscq, SenseKey));
        fixed (byte* packet = _packet.Bytes)
        {
            Debug.WriteLine(string.Format(GdRomDiagnostics.SPICommand, packet[0]));
            Debug.WriteLine(string.Format(GdRomDiagnostics.Params, Convert.ToHexString(new ReadOnlySpan<byte>(packet, 12))));
            _status.Check = SenseKey is 0 or 0xb ? 0u : 1u;
            switch ((uint)packet[0])
            {
                case SPI_TEST_UNIT:
                    Debug.WriteLine(GdRomDiagnostics.SPITESTUNIT);
                    _status.Check = _sectorNumber.Status == GD_BUSY ? 1u : 0u;
                    SetState(DriveState.ProcessPacketDone);
                    break;
                case SPI_REQ_MODE:
                    ProcessSpiRequestMode(packet);
                    break;
                case SPI_CD_READ:
                case SPI_CD_READ2:
                    ProcessSpiRead(packet);
                    break;
                case SPI_GET_TOC:
                    ProcessSpiToc(packet);
                    break;
                case 0x70:
                    Debug.WriteLine(GdRomDiagnostics.SPIUnknownX70);
                    SetState(DriveState.ProcessPacketDone);
                    break;
                case 0x71:
                    Debug.WriteLine(GdRomDiagnostics.SPIUnknownX71);
                    fixed (ushort* reply = Reply71)
                        EndSpiPio((byte*)reply, (uint)Reply71Size);
                    if (GdRom.Media.GetDiscType() == GdRomDiscType.GdRom || GdRom.Media.GetDiscType() == GdRomDiscType.CdRom_XA)
                        _sectorNumber.Status = GD_PAUSE;
                    else
                        _sectorNumber.Status = GD_STANDBY;
                    break;
                case SPI_SET_MODE:
                    ProcessSpiSetMode(packet);
                    break;
                case SPI_REQ_STAT:
                    ProcessSpiStatus(packet);
                    break;
                case SPI_REQ_ERROR:
                    ProcessSpiError(packet);
                    break;
                case SPI_REQ_SES:
                    ProcessSpiSession(packet);
                    break;
                case SPI_CD_OPEN:
                    ProcessSpiOpen();
                    break;
                case SPI_CD_PLAY:
                    ProcessSpiPlay(packet);
                    break;
                case SPI_CD_SEEK:
                    ProcessSpiSeek(packet);
                    break;
                case SPI_CD_SCAN:
                    ProcessSpiScan(packet);
                    break;
                case SPI_GET_SCD:
                    ProcessSpiSubcode(packet);
                    break;
                default:
                    Trace.TraceInformation(string.Format(GdRomDiagnostics.GDROMUnhandledSegaSPIFrame, packet[0]));
                    _status.Check = 1;
                    SenseKey = 5;
                    SenseAsc = 0x20;
                    SenseAscq = 0;
                    SetState(DriveState.ProcessPacketDone);
                    break;
            }
        }
    }
}
