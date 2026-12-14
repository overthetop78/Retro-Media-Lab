namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract partial class MapleLink
{
    private static Func<bool> _usePhysicalVmuMemory = null!;

    private static Action<Action> _runOnEmulationThread = null!;


    protected static bool UsePhysicalVmuMemory => _usePhysicalVmuMemory();


    protected static void RunOnEmulationThread(Action action) => _runOnEmulationThread(action);

}
