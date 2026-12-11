using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    internal static void InvalidateCddaSector() => _cddaIndex = CddaSize;
    internal static void ResetAudioSamples()
    {
        Array.Clear(CddaSector);
        InvalidateCddaSector();
    }

    internal static bool CddaPaused => _cdda.Status == CddaStatus.Paused;
    internal static bool CddaPlaying => _cdda.Status == CddaStatus.Playing;
    internal static bool CddaNoInfo => _cdda.Status == CddaStatus.NoInfo;

    internal static void CompleteCddaSector()
    {
        if (CddaPlaying && _scanStep != 0)
        {
            uint end = Media.CurrentDisc?.LeadOutFad ?? _cdda.EndAddress.Fad;
            long next = (long)_cdda.CurrentAddress.Fad - 1 + _scanStep;
            if (next <= GdRomMediaConstants.FirstFad || next >= end)
            {
                _cdda.CurrentAddress.Fad = (uint)Math.Clamp(next, (long)GdRomMediaConstants.FirstFad, Math.Max((long)GdRomMediaConstants.FirstFad, end - 1L));
                _cdda.Status = CddaStatus.Paused;
                _sectorNumber.Status = GD_PAUSE;
                _scanStep = 0;
            }
            else
                _cdda.CurrentAddress.Fad = (uint)next;
            return;
        }
        if (!CddaPlaying || _cdda.CurrentAddress.Fad < _cdda.EndAddress.Fad)
            return;
        if (_cdda.Repeats == 0)
        {
            _cdda.Status = CddaStatus.Terminated;
            _sectorNumber.Status = GD_PAUSE;
            return;
        }

        if (_cdda.Repeats != CddaInfiniteRepeat)
            _cdda.Repeats--;
        _cdda.CurrentAddress.Fad = _cdda.StartAddress.Fad;
    }
}
