using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    internal static uint ReadMem(uint address, uint size)
    {
        switch (address)
        {
            case GD_STATUS_Read:
                SetCommandInterrupt(false);
                if ((_driveSelect & 0x10) != 0)
                    return 0;
                Debug.WriteLine(string.Format(GdRomDiagnostics.GDROMSTATUSCancelIntV, _status.Full));
                return _status.Full;
            case GD_ALTSTAT_Read:
                return _status.Full;
            case GD_BYCTLLO:
                Debug.WriteLine(GdRomDiagnostics.GDROMReadFromGDBYCTLLO);
                return _byteCount.Low;
            case GD_BYCTLHI:
                Debug.WriteLine(GdRomDiagnostics.GDROMReadFromGDBYCTLHI);
                return _byteCount.High;
            case GD_DATA:
                if (size != 2)
                    Trace.TraceInformation(GdRomDiagnostics.GDROMBadSizeOnDATAREGRead);
                if (_state != DriveState.PioSendData || Pio.AtEnd)
                {
                    Trace.TraceInformation(GdRomDiagnostics.GDROMIllegalReadFromDATAUnderflow);
                }
                else
                {
                    uint value = Pio.Read();
                    _byteCount.Full -= (ushort)Math.Min((int)_byteCount.Full, sizeof(ushort));
                    if (Pio.AtEnd)
                    {
                        Verify(Pio.NextState != DriveState.PioSendData);
                        SetState(Pio.NextState);
                    }
                    else if (_byteCount.Full == 0)
                    {
                        SetState(DriveState.PioSendData);
                    }

                    return value;
                }

                return 0;
            case GD_DRVSEL:
                Debug.WriteLine(GdRomDiagnostics.GDROMReadFromDriveSel);
                return _driveSelect;
            case GD_ERROR_Read:
                Debug.WriteLine(GdRomDiagnostics.GDROMReadFromERRORRegister);
                _error.Sense = (uint)SenseKey;
                return _error.Full;
            case GD_IREASON_Read:
                Debug.WriteLine(GdRomDiagnostics.GDROMReadFromINTREASONRegister);
                return _interruptReason.Full;
            case GD_SECTNUM:
                return _sectorNumber.Full;
            default:
                Trace.TraceInformation(string.Format(GdRomDiagnostics.GDROMUnhandledReadFromAddressSize, address, size));
                return 0;
        }
    }
}
