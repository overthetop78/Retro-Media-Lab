using System.Diagnostics;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Drive;

internal sealed partial class SaturnCdDrive
{

    private void DoDataRead()
    {
        if (sh1.DmaChannel0TransferActive)
        {
            Span<byte> buffer = stackalloc byte[2448];
            buffer.Clear();
            bool valid = true;
            if (_drive.DiscFad < 150)
            {
                FadToMsfBcd((int)_drive.DiscFad, buffer[12..]);
                buffer[15] = 1;
            }
            else if (_drive.DiscFad >= GetTrackStartFad(-1))
            {
                Span<byte> sector = buffer[12..];
                MakeRingData(sector);
                FadToMsfBcd(unchecked((int)_drive.DiscFad), sector);
                sector[3] = 2;
                sector.Slice(4, 8).Clear();
                sector[6] = 28;
                sector[10] = 28;
                sector.Slice(2352 - 4, 4).Clear();
            }
            else
                valid = CdInterface.ReadSectorFad(_drive.DiscFad, buffer) != 0;

            uint destination = sh1.DmaChannel0Destination & 0x7FFFF;
            int words = sh1.DmaChannel0WordCount;
            if (valid && words <= (buffer.Length - 12) / 2 && (destination & 1) == 0)
            {
                CopyDmaWords(buffer.Slice(12, words * 2), memory.Sh1Dram, (int)destination);

                sh1.CompleteDmaChannel0Transfer();
            }
        }

        _drive.DiscFad++;
        if (_drive.DiscFad >= 150 && _drive.DiscFad < GetTrackStartFad(-1))
            CdInterface.ReadAheadFad(_drive.DiscFad);

        ygr.CompleteCdSector();
    }

    private static void CopyDmaWords(ReadOnlySpan<byte> source, Span<byte> ram, int destination)
    {
        int firstLength = Math.Min(source.Length, ram.Length - destination);
        CopyWords(source[..firstLength], ram.Slice(destination, firstLength));
        if (firstLength < source.Length)
            CopyWords(source[firstLength..], ram[..(source.Length - firstLength)]);
    }

    private static void CopyWords(ReadOnlySpan<byte> source, Span<byte> destination)
    {
        if (!BitConverter.IsLittleEndian)
        {
            source.CopyTo(destination);
            return;
        }
        BinaryPrimitives.ReverseEndianness(MemoryMarshal.Cast<byte, ushort>(source),
            MemoryMarshal.Cast<byte, ushort>(destination));
    }
}
