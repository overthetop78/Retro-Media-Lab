using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRomMediaConstants;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public sealed unsafe partial class GdRomMedia
{
    public void Unmount(object owner)
    {
        MountedDisc? mounted = Volatile.Read(ref _disc);
        if (mounted is null || !ReferenceEquals(mounted.Owner, owner))
            return;
        if (ReferenceEquals(Interlocked.CompareExchange(ref _disc, null, mounted), mounted))
            _drive.SetDisc();
    }

    internal void TermDrive()
    {
        CancelDiscSwap();
        Interlocked.Exchange(ref _disc, null);
        Volatile.Write(ref _nullDriveDiscType, (int)GdRomDiscType.NoDisk);
    }

    public void Term()
    {
        TermDrive();
        _drive.Bus.UnregisterEvent(_swapSchedulerId);
        _swapSchedulerId = -1;
    }
}
