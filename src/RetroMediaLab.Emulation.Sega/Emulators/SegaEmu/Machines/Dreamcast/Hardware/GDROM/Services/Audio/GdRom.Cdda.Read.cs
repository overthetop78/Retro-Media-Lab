using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    internal static void ReadCddaSample(out int left, out int right)
    {
        left = right = 0;
        if (CddaNoInfo)
        {
            InvalidateCddaSector();
            return;
        }

        if (!CddaPlaying)
            return;
        if (_cddaIndex >= CddaSize)
        {
            _cddaIndex = 0;
            fixed (short* sector = CddaSector)
                ReadCddaSector(sector);
        }

        if (!CddaPlaying)
            return;
        left = CddaSector[_cddaIndex++];
        right = CddaSector[_cddaIndex++];
        if (_cddaIndex == CddaSize)
            CompleteCddaSector();
    }

    internal static void ReadCddaSector(short* sector)
    {
        if (_cdda.Status == CddaStatus.Playing)
        {
            if (GdRom.Media.ReadSector((byte*)sector, _cdda.CurrentAddress.Fad, 1, GdRomMediaConstants.RawSectorSize, true) == 0)
            {
                _cdda.Status = CddaStatus.Terminated;
                _sectorNumber.Status = GD_PAUSE;
                new Span<byte>(sector, GdRomMediaConstants.RawSectorSize).Clear();
            }
            else
            {
                _cdda.CurrentAddress.Fad++;
            }
        }
        else
        {
            new Span<byte>(sector, GdRomMediaConstants.RawSectorSize).Clear();
        }
    }
}
