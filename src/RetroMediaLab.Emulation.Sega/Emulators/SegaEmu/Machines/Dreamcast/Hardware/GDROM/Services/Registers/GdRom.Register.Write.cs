using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    internal static void WriteMem(uint address, uint data, uint size)
    {
        switch (address)
        {
            case GD_BYCTLLO:
                Debug.WriteLine(string.Format(GdRomDiagnostics.GDROMWriteToGDBYCTLLOSize, data, size));
                _byteCount.Low = (byte)data;
                break;
            case GD_BYCTLHI:
                Debug.WriteLine(string.Format(GdRomDiagnostics.GDROMWriteToGDBYCTLHISize, data, size));
                _byteCount.High = (byte)data;
                break;
            case GD_DATA:
                if (size != sizeof(ushort))
                    Trace.TraceInformation(GdRomDiagnostics.GDROMBadSizeOnDATAREG);
                if (_state == DriveState.WaitPacket)
                {
                    fixed (ushort* packet = _packet.Words)
                        packet[_packet.Index] = (ushort)data;
                    _packet.Index++;
                    if (_packet.Index == SpiPacketWordCount)
                        SetState(DriveState.ProcessPacket);
                }
                else if (_state == DriveState.PioGetData)
                {
                    if (Pio.AtEnd)
                        return;
                    Pio.Write((ushort)data);
                    _byteCount.Full -= (ushort)Math.Min((int)_byteCount.Full, sizeof(ushort));
                    if (Pio.AtEnd)
                    {
                        Verify(Pio.NextState != DriveState.PioGetData);
                        SetState(Pio.NextState);
                    }
                }
                else
                {
                    Trace.TraceInformation(GdRomDiagnostics.GDROMIllegalWriteToDATA);
                }

                return;
            case GD_DEVCTRL_Write:
                _deviceControl = (byte)data;
                UpdateCommandInterrupt();
                break;
            case GD_DRVSEL:
                _driveSelect = (_driveSelect & DriveSelectPreservedMask) | (data & DriveSelectWritableMask);
                UpdateCommandInterrupt();
                if ((_driveSelect & 0x10) != 0)
                    Trace.TraceInformation(GdRomDiagnostics.GDDRVSELSlaveDriveSelected);
                break;
            case GD_FEATURES_Write:
                Debug.WriteLine(GdRomDiagnostics.GDROMWriteToGDFEATURES);
                _features.Full = (byte)data;
                break;
            case GD_SECTCNT_Write:
                Debug.WriteLine(string.Format(GdRomDiagnostics.GDROMWriteToSecCount, data));
                _sectorCount.Full = (byte)data;
                break;
            case GD_SECTNUM:
                Trace.TraceInformation(string.Format(GdRomDiagnostics.GDROMWriteToSecNumNotPossible, data));
                break;
            case GD_COMMAND_Write:
                if (size != sizeof(byte))
                {
                    Trace.TraceInformation(GdRomDiagnostics.GDROMBadSizeOnGDCOMMANDReg);
                }
                else if ((_driveSelect & 0x10) == 0)
                {
                    if (data != ATA_NOP && data != ATA_SOFT_RESET)
                        Verify(_state == DriveState.WaitCmd);
                    _ataCommand = (byte)data;
                    SetState(DriveState.ProcessAta);
                }
                else
                {
                    Debug.WriteLine(string.Format(GdRomDiagnostics.ATACommandToSlaveDriveIgnored, data));
                }

                break;
            default:
                Trace.TraceInformation(string.Format(GdRomDiagnostics.GDROMUnhandledWriteToAddressSize, address, data, size));
                break;
        }
    }
}
