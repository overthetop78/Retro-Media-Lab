using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRomMediaConstants;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public sealed unsafe partial class GdRomMedia
{
    public uint ReadSector(byte* destination, uint fad, uint count, uint sectorSize, bool stopOnMiss = false) => ReadSector(CurrentDisc, destination, fad, count, sectorSize, stopOnMiss);
    internal uint ReadSector(MountedDisc? disc, byte* destination, uint fad, uint count, uint sectorSize, bool stopOnMiss = false) => ReadSectors(disc, destination, default, false, fad, count, sectorSize, stopOnMiss);
    internal uint ReadSector(Memory<byte> destination, uint fad, uint count, uint sectorSize)
    {
        if ((ulong)count * sectorSize > (ulong)destination.Length)
            throw new ArgumentOutOfRangeException(nameof(count));
        return ReadSectors(CurrentDisc, null, destination, true, fad, count, sectorSize, false);
    }

    private uint ReadSectors(MountedDisc? disc, byte* pointer, Memory<byte> managed, bool useManaged, uint fad, uint count, uint sectorSize, bool stopOnMiss)
    {
        int size = checked((int)sectorSize);
        if (disc is null)
        {
            if (stopOnMiss)
                return 0;
            if (useManaged)
                managed.Span[..checked((int)((ulong)count * sectorSize))].Clear();
            else
                NativeMemory.Clear(pointer, (nuint)count * sectorSize);
            return count;
        }

        bool direct = !stopOnMiss && useManaged && size is DataSectorSize or RawSectorSize;
        byte[]? scratch = direct ? null : ArrayPool<byte>.Shared.Rent(RawSectorSize);
        try
        {
            for (uint i = 0; i < count; i++, fad++)
            {
                if (stopOnMiss && fad >= disc.LeadOutFad)
                    return i;
                Memory<byte> target = useManaged ? managed.Slice(checked((int)((ulong)i * sectorSize)), size) : default;
                Span<byte> output = useManaged ? target.Span : new Span<byte>(pointer, size);
                Memory<byte> transfer = direct ? target : scratch!.AsMemory(0, RawSectorSize);
                if (!TryReadSector(disc, fad, size, transfer))
                {
                    if (stopOnMiss)
                        return i;
                    output.Clear();
                    Array.Clear(Subchannel);
                }
                else
                {
                    if (!direct)
                    {
                        int offset = size == GdRomMediaConstants.HeaderlessSectorSize ? RawSectorSize - size : 0;
                        transfer.Span.Slice(offset, size).CopyTo(output);
                    }

                    if (disc.ReadSubchannel?.Invoke((int)fad)is { Length: GdRomMediaConstants.SubchannelSize } subchannel)
                        subchannel.CopyTo(Subchannel, 0);
                    else
                        Array.Clear(Subchannel);
                }

                if (!useManaged)
                    pointer += size;
            }

            return count;
        }
        finally
        {
            if (scratch is not null)
                ArrayPool<byte>.Shared.Return(scratch);
        }
    }

    private bool TryReadSector(MountedDisc disc, uint fad, int size, Memory<byte> transfer)
    {
        GdRomMediaTrack? track = null;
        for (int i = disc.Tracks.Length - 1; i >= 0; i--)
        {
            GdRomMediaTrack candidate = disc.Tracks[i];
            if (fad >= candidate.StartFad && fad < candidate.EndFadExclusive)
            {
                track = candidate;
                break;
            }
        }

        if (track is null || fad > int.MaxValue)
            return false;
        int address = (int)fad;
        if (size == DataSectorSize)
            return !track.Value.IsAudio && disc.ReadData(address, transfer[..DataSectorSize]);
        if (size is not (RawSectorSize or GdRomMediaConstants.HeaderlessSectorSize))
            return false;
        return track.Value.IsAudio
            ? disc.ReadAudio(address, transfer[..RawSectorSize])
            : disc.ReadRaw(address, transfer[..RawSectorSize]);
    }
}
