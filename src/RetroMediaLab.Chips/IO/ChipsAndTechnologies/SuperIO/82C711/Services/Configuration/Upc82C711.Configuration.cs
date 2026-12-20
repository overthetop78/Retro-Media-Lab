using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Contracts;
using UpcConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Constants.Upc82C711Constants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services.Configuration;

/// <summary>Configuration and port decoding of the 82C711, independent of its child controllers.</summary>
/// <remarks>CHIPS 82C711/712 datasheet, sections 6.2–6.3. Only PowerOn clears CR0–CR3;
/// resetting a child controller must not recreate this object.</remarks>
internal sealed partial class Upc82C711Configuration
:RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Interfaces.IUpc82C711Configuration{
    private readonly byte[] _registers = new byte[UpcConstants.RegisterCount];
    private int _unlockWrites;
    private int _index;

    public Upc82C711Configuration() => PowerOn();

    public bool IsUnlocked => _unlockWrites == UpcConstants.UnlockWrites;

    public void PowerOn()
    {
        Array.Clear(_registers);
        _registers[UpcConstants.EnableRegister] = UpcConstants.InitialEnable;
        _registers[UpcConstants.AddressRegister] = UpcConstants.InitialAddress;
        _registers[UpcConstants.SerialRegister] = UpcConstants.InitialSerial;
        _unlockWrites = 0;
        _index = 0;
    }

    public byte Read(int address)
    {
        if (!IsUnlocked) _unlockWrites = 0;
        return address == UpcConstants.ConfigurationDataAddress && IsUnlocked && _index < UpcConstants.RegisterCount
            && Enabled(UpcConstants.AddressRegister, UpcConstants.ConfigurationReadEnable) ? _registers[_index] : UpcConstants.OpenBus;
    }

    /// <summary>Returns true only for writes consumed by the configuration ports.</summary>
    public bool Write(int address, byte value)
    {
        if (address != UpcConstants.ConfigurationAddress && !IsUnlocked) _unlockWrites = 0;
        if (address == UpcConstants.ConfigurationAddress)
        {
            if (IsUnlocked)
            {
                if (value == UpcConstants.Lock) _unlockWrites = 0;
                else _index = value & UpcConstants.RegisterMask;
            }
            else _unlockWrites = value == UpcConstants.Unlock ? _unlockWrites + 1 : 0;
            return true;
        }
        if (address != UpcConstants.ConfigurationDataAddress) return false;
        if (IsUnlocked && _index < UpcConstants.RegisterCount) _registers[_index] = value;
        return true;
    }

    public bool TryDecode(int address, out UpcPeripheral peripheral, out int register)
    {
        peripheral = UpcPeripheral.None;
        register = 0;
        if (address == UpcConstants.ConfigurationAddress || address == UpcConstants.ConfigurationDataAddress)
        {
            peripheral = UpcPeripheral.Configuration;
            register = address - UpcConstants.ConfigurationAddress;
        }
        else if (Enabled(UpcConstants.EnableRegister, UpcConstants.IdeEnable) && address == UpcConstants.IdeControl)
        {
            peripheral = UpcPeripheral.IdeControl;
            register = address & UpcConstants.EightRegisterMask;
        }
        else if (Enabled(UpcConstants.EnableRegister, UpcConstants.IdeEnable) && InRange(address, UpcConstants.IdeBase, UpcConstants.EightRegisterMask))
        {
            peripheral = UpcPeripheral.Ide;
            register = address & UpcConstants.EightRegisterMask;
        }
        else if (Enabled(UpcConstants.EnableRegister, UpcConstants.FloppyEnable) && InRange(address, UpcConstants.FloppyBase, UpcConstants.EightRegisterMask)
            && address != UpcConstants.IdeControl)
        {
            peripheral = UpcPeripheral.Floppy;
            register = address & UpcConstants.EightRegisterMask;
        }

        // Serial decoding has priority over LPT and the fixed blocks when their addresses overlap.
        var parallel = UpcConstants.ParallelAddresses[_registers[UpcConstants.AddressRegister] & UpcConstants.ParallelSelectionMask];
        if (parallel != 0 && Enabled(UpcConstants.AddressRegister, UpcConstants.ParallelEnable)
            && InRange(address, parallel, UpcConstants.FourRegisterMask))
        {
            peripheral = UpcPeripheral.Parallel;
            register = address & UpcConstants.FourRegisterMask;
        }
        if (Enabled(UpcConstants.SerialRegister, UpcConstants.Serial1Enable)
            && InRange(address, SerialAddress(false), UpcConstants.EightRegisterMask))
        {
            peripheral = UpcPeripheral.Serial1;
            register = address & UpcConstants.EightRegisterMask;
        }
        if (Enabled(UpcConstants.SerialRegister, UpcConstants.Serial2Enable)
            && InRange(address, SerialAddress(true), UpcConstants.EightRegisterMask))
        {
            peripheral = UpcPeripheral.Serial2;
            register = address & UpcConstants.EightRegisterMask;
        }
        return peripheral != UpcPeripheral.None;
    }

    private bool Enabled(int index, int mask) => (_registers[index] & mask) == mask;

    private static bool InRange(int address, int start, int mask) => (address & ~mask) == start;

    private int SerialAddress(bool second)
    {
        var shift = second ? UpcConstants.Serial2SelectionShift : 0;
        var selection = (_registers[UpcConstants.SerialRegister] >> shift) & UpcConstants.SerialSelectionMask;
        if (selection == 0) return UpcConstants.SerialCom1;
        if (selection == 1) return UpcConstants.SerialCom2;
        var pair = (_registers[UpcConstants.AddressRegister] >> UpcConstants.AuxiliarySerialShift) & UpcConstants.SerialSelectionMask;
        return UpcConstants.AuxiliarySerialAddresses[pair * UpcConstants.AuxiliarySerialPairSize
            + selection - UpcConstants.AuxiliarySerialFirstSelection];
    }
}
