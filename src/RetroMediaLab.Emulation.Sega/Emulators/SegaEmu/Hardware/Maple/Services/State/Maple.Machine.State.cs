namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

public sealed partial class MapleMachine
{

    public void ClearDigests()
    {
        Array.Clear(this.Settings.EepromDigest);
        Array.Clear(this.Settings.VmuDigest);
    }

    public void SerializeDevices(BinaryWriter writer, Action<BinaryWriter>? captureController = null) => this.Configuration.SerializeDevices(writer, captureController);

    public void DeserializeDevices(BinaryReader reader, bool rollback, Action<BinaryReader>? restoreController = null) =>
        this.Configuration.DeserializeDevices(reader, rollback, restoreController);

}
