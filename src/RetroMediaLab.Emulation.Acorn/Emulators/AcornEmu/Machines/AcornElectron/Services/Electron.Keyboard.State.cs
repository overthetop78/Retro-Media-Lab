namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.AcornElectron.Services;
internal sealed partial class ElectronKeyboard
{
    internal EmulationKey[] CaptureState() => _keys.OrderBy(key => key).ToArray();
    internal bool CanRestoreState(EmulationKey[] keys) => keys is not null && keys.All(key => Enum.IsDefined(key));
    internal void RestoreState(EmulationKey[] keys)
    {
        if (!CanRestoreState(keys)) throw new ArgumentException(null, nameof(keys));
        _keys.Clear(); _keys.UnionWith(keys);
    }
}
