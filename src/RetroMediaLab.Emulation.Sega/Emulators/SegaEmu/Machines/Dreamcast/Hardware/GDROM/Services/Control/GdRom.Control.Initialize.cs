using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal static unsafe partial class GdRom
{
    internal static void RegInit()
    {
        _schedulerId = Bus.RegisterEvent(ScheduleMechanical);
        try { DiscChange(); }
        catch
        {
            Bus.UnregisterEvent(_schedulerId);
            _schedulerId = -1;
            throw;
        }
    }
}
