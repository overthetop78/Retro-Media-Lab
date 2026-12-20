using RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Contracts;
using ChipSelect80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.ChipSelect80186Constants;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private ushort _upperChipSelect;
    private ushort _lowerChipSelect;
    private ushort _peripheralChipSelect;
    private ushort _middleChipSelect;
    private ushort _middleChipSelectSize;
    private int _chipSelectWritten;
    public Cpu80186ChipSelect ActiveChipSelect { get; private set; }
    public Action<Cpu80186ChipSelect>? ChipSelectChanged { get; set; }
    public bool LatchedAddress1 { get; private set; }
    public bool LatchedAddress2 { get; private set; }

    private void ResetChipSelects()
    {
        _upperChipSelect = ChipSelect80186Constants.ResetUpper;
        _lowerChipSelect = _peripheralChipSelect = _middleChipSelect = _middleChipSelectSize = 0;
        _chipSelectWritten = ChipSelect80186Constants.UpperWritten;
        LatchedAddress1 = LatchedAddress2 = false;
        EndExternalBus();
    }

    private ushort ReadChipSelectRegister(int offset) => offset switch
    {
        ChipSelect80186Constants.UpperRegister => _upperChipSelect,
        ChipSelect80186Constants.LowerRegister => _lowerChipSelect,
        ChipSelect80186Constants.PeripheralRegister => _peripheralChipSelect,
        ChipSelect80186Constants.MiddleRegister => _middleChipSelect,
        ChipSelect80186Constants.MiddleSizeRegister => _middleChipSelectSize,
        _ => 0
    };

    private void WriteChipSelectRegister(int offset, ushort value)
    {
        switch (offset)
        {
            case ChipSelect80186Constants.UpperRegister:
                _upperChipSelect = (ushort)(value | ChipSelect80186Constants.UpperFixedBits);
                _chipSelectWritten |= ChipSelect80186Constants.UpperWritten;
                break;
            case ChipSelect80186Constants.LowerRegister:
                _lowerChipSelect = (ushort)((value & ChipSelect80186Constants.LowerWritableBits) | ChipSelect80186Constants.BoundaryFixedBits);
                _chipSelectWritten |= ChipSelect80186Constants.LowerWritten;
                break;
            case ChipSelect80186Constants.PeripheralRegister:
                _peripheralChipSelect = (ushort)(value | ChipSelect80186Constants.BoundaryFixedBits);
                _chipSelectWritten |= ChipSelect80186Constants.PeripheralWritten;
                break;
            case ChipSelect80186Constants.MiddleRegister:
                _middleChipSelect = (ushort)(value | ChipSelect80186Constants.MiddleFixedBits);
                _chipSelectWritten |= ChipSelect80186Constants.MiddleWritten;
                break;
            case ChipSelect80186Constants.MiddleSizeRegister:
                _middleChipSelectSize = (ushort)(value | ChipSelect80186Constants.MiddleSizeFixedBits);
                _chipSelectWritten |= ChipSelect80186Constants.MiddleSizeWritten;
                break;
        }
    }

    public Cpu80186ChipSelect SelectBusTargets(int address, bool memory)
    {
        var selected = Cpu80186ChipSelect.None;
        if (memory)
        {
            var upperStart = (_upperChipSelect & ChipSelect80186Constants.BoundaryMask) << ChipSelect80186Constants.BoundaryShift;
            if (address >= upperStart) selected |= Cpu80186ChipSelect.Upper;
            if ((_chipSelectWritten & ChipSelect80186Constants.LowerWritten) != 0)
            {
                var lowerEnd = ((_lowerChipSelect | ChipSelect80186Constants.BoundaryTail) << ChipSelect80186Constants.BoundaryShift) | ChipSelect80186Constants.AddressLowBits;
                if (address <= lowerEnd) selected |= Cpu80186ChipSelect.Lower;
            }
            if ((_chipSelectWritten & (ChipSelect80186Constants.MiddleWritten | ChipSelect80186Constants.MiddleSizeWritten)) == (ChipSelect80186Constants.MiddleWritten | ChipSelect80186Constants.MiddleSizeWritten))
            {
                var size = (_middleChipSelectSize & ChipSelect80186Constants.MiddleSizeMask) << ChipSelect80186Constants.MiddleSizeShift;
                var start = (_middleChipSelect & ChipSelect80186Constants.MiddleBoundaryMask) << ChipSelect80186Constants.BoundaryShift;
                var relative = address - start;
                // Les combinaisons non one-hot et les bases non alignées sont indéfinies sur la puce.
                if (size > 0 && (size & (size - 1)) == 0 && (start & (size - 1)) == 0 && relative >= 0 && relative < size)
                    selected |= (Cpu80186ChipSelect)((int)Cpu80186ChipSelect.Middle0 << (relative / (size / ChipSelect80186Constants.MiddleCount)));
            }
        }
        if ((_chipSelectWritten & (ChipSelect80186Constants.PeripheralWritten | ChipSelect80186Constants.MiddleSizeWritten)) == (ChipSelect80186Constants.PeripheralWritten | ChipSelect80186Constants.MiddleSizeWritten) &&
            ((_middleChipSelectSize & ChipSelect80186Constants.PeripheralsInMemory) != 0) == memory)
        {
            var start = (_peripheralChipSelect & ChipSelect80186Constants.BoundaryMask) << ChipSelect80186Constants.BoundaryShift;
            var relative = address - start;
            var count = (_middleChipSelectSize & ChipSelect80186Constants.ExtendedPeripherals) != 0 ? ChipSelect80186Constants.PeripheralCount : ChipSelect80186Constants.PeripheralBasicCount;
            if (relative >= 0 && relative < count * ChipSelect80186Constants.PeripheralBlockBytes)
                selected |= (Cpu80186ChipSelect)((int)Cpu80186ChipSelect.Peripheral0 << (relative / ChipSelect80186Constants.PeripheralBlockBytes));
        }
        return selected;
    }

    private int ChipSelectWaits(Cpu80186ChipSelect selected)
    {
        var waits = 0;
        if ((selected & Cpu80186ChipSelect.Upper) != 0) waits = _upperChipSelect & ChipSelect80186Constants.WaitMask;
        if ((selected & Cpu80186ChipSelect.Lower) != 0) waits = Math.Max(waits, _lowerChipSelect & ChipSelect80186Constants.WaitMask);
        var middle = Cpu80186ChipSelect.Middle0 | Cpu80186ChipSelect.Middle1 | Cpu80186ChipSelect.Middle2 | Cpu80186ChipSelect.Middle3;
        if ((selected & middle) != 0) waits = Math.Max(waits, _middleChipSelect & ChipSelect80186Constants.WaitMask);
        var lowPeripherals = Cpu80186ChipSelect.Peripheral0 | Cpu80186ChipSelect.Peripheral1 | Cpu80186ChipSelect.Peripheral2 | Cpu80186ChipSelect.Peripheral3;
        if ((selected & lowPeripherals) != 0) waits = Math.Max(waits, _peripheralChipSelect & ChipSelect80186Constants.WaitMask);
        var highPeripherals = Cpu80186ChipSelect.Peripheral4 | Cpu80186ChipSelect.Peripheral5 | Cpu80186ChipSelect.Peripheral6;
        if ((selected & highPeripherals) != 0) waits = Math.Max(waits, _middleChipSelectSize & ChipSelect80186Constants.WaitMask);
        return waits;
    }

    private void BeginExternalBus(int address, bool memory, bool waitStates = true)
    {
        PrepareExecutionBus();
        LatchedAddress1 = (address & ChipSelect80186Constants.Address1) != 0;
        LatchedAddress2 = (address & ChipSelect80186Constants.Address2) != 0;
        ActiveChipSelect = SelectBusTargets(address, memory);
        if (waitStates && !IsInstructionFetch)
        {
            var waits = ChipSelectWaits(ActiveChipSelect);
            _busPenalty += waits;
            _executionWaitClocks += waits;
        }
        ChipSelectChanged?.Invoke(ActiveChipSelect);
    }

    private void EndExternalBus()
    {
        ActiveChipSelect = Cpu80186ChipSelect.None;
        ChipSelectChanged?.Invoke(Cpu80186ChipSelect.None);
    }
}
