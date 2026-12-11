using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    private static void ProcessSpiSeek(byte* packet)
    {
        {
            _scanStep = 0;
            uint parameterType = (uint)packet[1] & 7;
            Debug.WriteLine(string.Format(GdRomDiagnostics.SPICDSEEKParamType, parameterType));
            _sectorNumber.Status = GD_PAUSE;
            if (_cdda.Status == CddaStatus.Playing)
                _cdda.Status = CddaStatus.Paused;
            if (parameterType is 1 or 2)
            {
                bool msf = parameterType == 2;
                InvalidateCddaSector();
                _cdda.StartAddress.Fad = _cdda.CurrentAddress.Fad = GetFad(&packet[2], msf);
#if STRICT_MODE
                        _sectorNumber.Status = GD_SEEK;
                        _status.Dsc = 0;
                        GdRom.Bus.RequestEvent(_schedulerId, GdRom.Bus.ClockFrequency / 50);
#else
                _status.Dsc = 1;
#endif
            }
            else if (parameterType == 3)
            {
                InvalidateCddaSector();
                _cdda.StartAddress.Fad = _cdda.CurrentAddress.Fad = 150;
                _cdda.Status = CddaStatus.NoInfo;
#if STRICT_MODE
                        _sectorNumber.Status = GD_BUSY;
                        _status.Dsc = 0;
                        GdRom.Bus.RequestEvent(_schedulerId, GdRom.Bus.ClockFrequency / 50);
#else
                _sectorNumber.Status = GD_STANDBY;
                _status.Dsc = 1;
#endif
            }
            else if (parameterType == 4)
            {
            }
            else
            {
                RejectSpiParameter();
                return;
            }

            Debug.WriteLine(string.Format(GdRomDiagnostics.CDDAStartAddrEndAddrRepeatsStatusCurrAddr, _cdda.StartAddress.Fad, _cdda.EndAddress.Fad, _cdda.Repeats, _cdda.Status, _cdda.CurrentAddress.Fad));
            SetState(DriveState.ProcessPacketDone);
            return;
        }
    }
}
