namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public sealed partial class MapleMachine
{

    public void ClearDigests()
    {
        Array.Clear(this.Settings.EepromDigest);
        Array.Clear(this.Settings.VmuDigest);
    }

    public void SerializeDevices(BinaryWriter writer, Action<BinaryWriter>? captureController = null) => this.Configuration.SerializeDevices(writer, captureController);

    public void DeserializeDevices(BinaryReader reader, int version, bool rollback, Action<BinaryReader, int>? restoreController = null) =>
        this.Configuration.DeserializeDevices(reader, version, rollback, restoreController);

}
