using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Constants;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Serial.Services;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

public sealed partial class Upc82C711
{
    private readonly SerialController _serial = new(
        CrystalClockFrequency, CrystalClockFrequency, Upc82C711SerialConstants.ClockDivider);

    public Action<bool>? SerialInterruptChanged
    {
        get => _serial.InterruptChanged;
        set => _serial.InterruptChanged = value;
    }

    public bool SerialInterrupt => _serial.Irq;
    public void AdvanceSerial(int crystalTicks) => _serial.Advance(crystalTicks);
    public void ResetSerial() => _serial.Reset();
    public byte[] SaveSerialContext() => _serial.SaveContext();
    public bool CanLoadSerialContext(ReadOnlySpan<byte> state) => _serial.CanLoadContext(state);
    public void LoadSerialContext(ReadOnlySpan<byte> state) => _serial.LoadContext(state);
}
