using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    private static void ProcessSpiPlay(byte* packet)
    {
        {
            _scanStep = 0;
            uint parameterType = (uint)packet[1] & 7;
            Debug.WriteLine(string.Format(GdRomDiagnostics.SPICDPLAYParamType, parameterType));
            if (parameterType is 1 or 2)
            {
                bool msf = parameterType == 2;
                InvalidateCddaSector();
                _cdda.CurrentAddress.Fad = _cdda.StartAddress.Fad = GetFad(&packet[2], msf);
                _cdda.EndAddress.Fad = GetFad(&packet[8], msf);
                if (_cdda.EndAddress.Fad == 0)
                {
                    byte* session = stackalloc byte[6]
                    {
                        0,
                        0,
                        0,
                        0,
                        0,
                        0
                    };
                    GdRom.Media.GetSessionInfo(session, 0);
                    _cdda.EndAddress.Fad = (uint)((session[3] << 16) | (session[4] << 8) | session[5]);
                }

                _cdda.Repeats = (uint)packet[6] & 0xf;
                _cdda.Status = CddaStatus.Playing;
                _sectorNumber.Status = GD_PLAY;
                _status.Dsc = 1;
            }
            else if (parameterType == 7)
            {
                if (_cdda.Status == CddaStatus.Paused)
                {
                    if (_cdda.CurrentAddress.Fad > _cdda.EndAddress.Fad)
                    {
                        _cdda.Status = CddaStatus.Terminated;
                        _sectorNumber.Status = GD_STANDBY;
                    }
                    else
                    {
                        _cdda.Status = CddaStatus.Playing;
                        _sectorNumber.Status = GD_PLAY;
                    }
                }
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
