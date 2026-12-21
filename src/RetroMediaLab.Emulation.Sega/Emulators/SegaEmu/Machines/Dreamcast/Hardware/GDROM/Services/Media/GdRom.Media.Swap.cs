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
        _drive.SetDisc();
    }

    public void Init() => _swapSchedulerId = _drive.Bus.RegisterEvent(() => FinishDiscSwap(0, 0, 0, 0));
    public void BeginDiscSwap()
    {
        _drive.SetDiscSwapBusy();
        _drive.Bus.RequestEvent(_swapSchedulerId, _drive.Bus.ClockFrequency);
    }

    private void CancelDiscSwap()
    {
        if (_swapSchedulerId >= 0)
            _drive.Bus.RequestEvent(_swapSchedulerId, -1);
    }

    private int FinishDiscSwap(int tag, int cycles, int jitter, nint argument)
    {
        _drive.SenseAsc = IsLoaded() ? 0x28 : 0x29;
        _drive.SenseAscq = 0;
        _drive.SenseKey = 6;
        _drive.SetDisc();
        return 0;
    }
}
