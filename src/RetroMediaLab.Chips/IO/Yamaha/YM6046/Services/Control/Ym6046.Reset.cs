namespace RetroMediaLab.Chips.IO.Yamaha.YM6046;

public sealed partial class Ym6046
{
    public void Reset(byte versionPins)
    {
        Array.Clear(_registers);
        _registers[0] = versionPins;
        _registers[TransmitA] = ResetTransmit;
        _registers[TransmitB] = ResetTransmit;
        _registers[TransmitExtension] = ResetExtensionTransmit;
    }
}
