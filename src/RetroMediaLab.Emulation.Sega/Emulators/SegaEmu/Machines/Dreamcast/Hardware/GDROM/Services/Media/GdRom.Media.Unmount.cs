using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRomMediaConstants;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public sealed unsafe partial class GdRomMedia
{
    public void Unmount(object? owner, bool? lidOpen = null)
    {
        MountedDisc? mounted = Volatile.Read(ref _disc);
        bool detached = mounted is not null && ReferenceEquals(mounted.Owner, owner)
            && ReferenceEquals(Interlocked.CompareExchange(ref _disc, null, mounted), mounted);
        try
        {
            if (lidOpen is bool open)
            {
                Volatile.Write(ref _nullDriveDiscType, (int)(open ? GdRomDiscType.Open : GdRomDiscType.NoDisk));
                CancelDiscSwap();
            }
        }
        finally
        {
            if (detached || lidOpen.HasValue)
                _drive.SetDisc();
        }
    }

    internal void TermDrive()
    {
        try
        {
            CancelDiscSwap();
        }
        finally
        {
            Interlocked.Exchange(ref _disc, null);
            Volatile.Write(ref _nullDriveDiscType, (int)GdRomDiscType.NoDisk);
        }
    }

    public void Term()
    {
        try
        {
            TermDrive();
        }
        finally
        {
            int schedulerId = _swapSchedulerId;
            _swapSchedulerId = -1;
            if (schedulerId >= 0)
                _drive.Bus.UnregisterEvent(schedulerId);
        }
    }
}
