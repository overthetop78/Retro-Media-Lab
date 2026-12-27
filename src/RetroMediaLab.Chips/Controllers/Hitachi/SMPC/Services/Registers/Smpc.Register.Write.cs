namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    public void WriteByte(uint address, byte value)
    {
        address &= RegisterAddressMask;
        if ((address & RegisterOddAddressBit) == 0)
            return;
        if (address <= InputAddressEnd || address == CommandAddress)
            _state.Registers[address >> RegisterByteShift] = value;
        else if (address is Port1Address or Port2Address or Direction1Address or Direction2Address)
        {
            value &= PeripheralPinMask;
            if (address is Direction1Address or Direction2Address)
                _state.Registers[address >> RegisterByteShift] = value;
        }

        switch (address)
        {
            case InputAddressStart:
                bool continuation = ((value ^ _lastContinueInput) & IntbackContinueMask) != 0;
                if (_state.IntbackPhase != SmpcIntbackPhase.Idle)
                {
                    if (_state.IntbackPhase == SmpcIntbackPhase.WaitingForContinue
                        && _state.FirstPeripheral != 0 && continuation)
                        ContinueIntback();
                    else if ((value & IntbackBreakMask) != 0)
                    {
                        EndIntback();
                        _state.Status &= PeripheralModeBitsMask;
                    }
                    else if (continuation)
                        ContinueIntback();
                }
                _lastContinueInput = value;
                return;
            case CommandAddress:
                QueueCommand(value);
                return;
            case StatusFlagAddress:
                if ((value & StatusFlagSetMask) != 0)
                    _state.StatusFlag = StatusFlagSetMask;
                return;
            case Port1Address:
            case Port2Address:
            {
                int index = (int)((address - Port1Address) >> RegisterByteShift);
                _state.PortDataLatches[index] = value;
                UpdateDirectPort(index);
                break;
            }
            case Direction1Address:
            case Direction2Address:
                UpdateDirectPort((int)((address - Direction1Address) >> RegisterByteShift));
                break;
            case IoSelectAddress:
                _state.IoSelect = (byte)(value & PortSelectMask);
                UpdateDirectPort(Port1Index);
                UpdateDirectPort(Port2Index);
                break;
            case ExternalLatchAddress:
                _state.ExternalLatchEnable = (byte)(value & PortSelectMask);
                break;
            default:
                return;
        }
    }

    public void WriteWord(uint address, ushort value) { }

    public void WriteLong(uint address, uint value) { }
}
