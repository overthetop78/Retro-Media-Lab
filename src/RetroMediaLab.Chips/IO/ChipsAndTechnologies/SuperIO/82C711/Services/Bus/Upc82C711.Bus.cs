using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Contracts;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

public sealed partial class Upc82C711
{
    public byte Read(int address)
    {
        // Every I/O transaction can interrupt the configuration unlock sequence.
        byte configuration = Configuration.Read(address);
        if (!Configuration.TryDecode(address, out var peripheral, out int register)) return 0xff;
        if (peripheral == UpcPeripheral.Configuration) return configuration;
        if (peripheral == UpcPeripheral.Serial1) return _serial.Read(register);
        if (peripheral == UpcPeripheral.Parallel) return ReadParallel(register);
        if (peripheral != UpcPeripheral.Floppy) return ReadPeripheral?.Invoke(peripheral, register) ?? 0xff;
        return register switch
        {
            4 => Floppy.ReadMainStatus(),
            5 => Floppy.ReadFifo(),
            // Only D7 is driven by the floppy block; the IDE device supplies D0..6.
            7 => (byte)((ReadPeripheral?.Invoke(UpcPeripheral.IdeControl, 7) ?? 0xff) & 0x7f |
                (DiskChanged?.Invoke(SelectedDrive) == true ? 0x80 : 0)),
            _ => 0xff
        };
    }

    public void Write(int address, byte value)
    {
        if (Configuration.Write(address, value)) return;
        if (!Configuration.TryDecode(address, out var peripheral, out int register)) return;
        if (peripheral == UpcPeripheral.Parallel)
        {
            WriteParallel(register, value);
            return;
        }
        if (peripheral == UpcPeripheral.Serial1)
        {
            _serial.Write(register, value);
            return;
        }
        if (peripheral != UpcPeripheral.Floppy)
        {
            WritePeripheral?.Invoke(peripheral, register, value);
            return;
        }
        switch (register)
        {
            case 2: WriteDriveControl(value); break;
            case 5: Floppy.WriteFifo(value); break;
            case 7: WriteRateControl(value); break;
            // MSR is read-only on the CMOS 82C711, unlike some NMOS 765s.
        }
    }
}
