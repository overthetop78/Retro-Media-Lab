using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Dictionaries;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private readonly Hks0100TouchScreen _touchScreen = new();

    private void AttachSerialPeripherals()
    {
        if (Sh4.Platform.IsConsole &&
            DreamcastSettings.Content.GameId == DreamcastGamePatches.TouchScreenProductId)
        {
            _touchScreen.Reset();
            Sh4.AttachSerialFifoPeripheral(_touchScreen);
        }
    }

    private void DetachSerialPeripherals() => Sh4.DetachSerialFifoPeripheral(_touchScreen);
}
