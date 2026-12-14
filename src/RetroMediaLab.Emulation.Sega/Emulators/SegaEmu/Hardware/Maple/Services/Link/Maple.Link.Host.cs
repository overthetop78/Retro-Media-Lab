using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract partial class MapleLink
{
    private static Func<bool> _usePhysicalVmuMemory = null!;

    private static Action<Action> _runOnEmulationThread = null!;


    protected static bool UsePhysicalVmuMemory => _usePhysicalVmuMemory();


    protected static void RunOnEmulationThread(Action action) => _runOnEmulationThread(action);

}
