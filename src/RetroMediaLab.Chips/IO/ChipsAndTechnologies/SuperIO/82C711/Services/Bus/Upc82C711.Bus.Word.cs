using UpcConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Constants.Upc82C711Constants;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Contracts;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

public sealed partial class Upc82C711
{
    public Func<ushort>? ReadIdeData { get; set; }
    public Action<ushort>? WriteIdeData { get; set; }

    public ushort ReadWord(int address)
    {
        if (address == UpcConstants.IdeBase && Configuration.TryDecode(address, out var peripheral, out _)
            && peripheral == UpcPeripheral.Ide)
            return ReadIdeData?.Invoke() ?? ushort.MaxValue;

        return Read(address);
    }

    public void WriteWord(int address, ushort value)
    {
        if (address == UpcConstants.IdeBase && Configuration.TryDecode(address, out var peripheral, out _)
            && peripheral == UpcPeripheral.Ide)
            WriteIdeData?.Invoke(value);
        else
            Write(address, (byte)value);
    }
}
