using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM.GdRomMediaConstants;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
public sealed unsafe partial class GdRomMedia
{
    public void SetLidOpen(bool open)
    {
        CancelDiscSwap();
        Volatile.Write(ref _nullDriveDiscType, (int)(open ? GdRomDiscType.Open : GdRomDiscType.NoDisk));
        GdRom.SetDisc();
    }

    public void Init() => _swapSchedulerId = GdRom.Bus.RegisterEvent(() => FinishDiscSwap(0, 0, 0, 0));
    public void BeginDiscSwap()
    {
        GdRom.SetDiscSwapBusy();
        GdRom.Bus.RequestEvent(_swapSchedulerId, GdRom.Bus.ClockFrequency);
    }

    private void CancelDiscSwap()
    {
        if (_swapSchedulerId >= 0)
            GdRom.Bus.RequestEvent(_swapSchedulerId, -1);
    }

    private int FinishDiscSwap(int tag, int cycles, int jitter, nint argument)
    {
        GdRom.SenseAsc = IsLoaded() ? 0x28 : 0x29;
        GdRom.SenseAscq = 0;
        GdRom.SenseKey = 6;
        GdRom.SetDisc();
        return 0;
    }
}
