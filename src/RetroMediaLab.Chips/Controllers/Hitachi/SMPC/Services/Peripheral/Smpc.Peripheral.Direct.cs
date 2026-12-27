namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    public byte ExternalLatchEnable => (byte)(_state.ExternalLatchEnable
        & (((_state.IoSelect & Port1SelectBit) == 0 || (_state.DataDirection[Port1Index] & PeripheralThMode) == 0 ? Port1SelectBit : 0)
        | ((_state.IoSelect & Port2SelectBit) == 0 || (_state.DataDirection[Port2Index] & PeripheralThMode) == 0 ? Port2SelectBit : 0)));

    private void UpdateDirectPort(int index)
    {
        var port = index == Port1Index ? _bus.Port1 : _bus.Port2;
        ReadOnlySpan<byte> data = port.Data;
        bool direct = (_state.IoSelect & (Port1SelectBit << index)) != 0;
        byte direction = direct ? _state.DataDirection[index] : (byte)0;
        byte latch = direct ? _state.PortDataLatches[index] : (byte)0;
        byte pins = PeripheralPinMask;
        if (data[PeripheralHeaderIndex] != PeripheralDisconnected)
        {
            pins = data[PeripheralHeaderIndex] switch
            {
                PeripheralGunHeader when data[PeripheralIdIndex] == PeripheralGunId => PeripheralDigitalPins,
                PeripheralSingle => data[PeripheralIdIndex] switch
                {
                    PeripheralDigitalId => PeripheralDigitalPins,
                    PeripheralAnalogId or PeripheralKeyboardId => PeripheralAnalogPins,
                    PeripheralMouseId => PeripheralMousePins,
                    _ => PeripheralAnalogPins
                },
                _ => PeripheralAnalogPins
            };
            if ((direction & PeripheralThreeWireMode) == PeripheralThreeWireMode)
            {
                pins = (latch & PeripheralThreeWireMode) switch
                {
                    PeripheralThreeWireMode => (byte)(PeripheralReady | PeripheralIdentifyMask | (data[PeripheralSecondDataIndex] & PeripheralStartMask)),
                    PeripheralTrMode => (byte)(PeripheralReady | ((data[PeripheralFirstDataIndex] >> PeripheralDataShift) & PeripheralNibbleMask)),
                    PeripheralThMode => (byte)(PeripheralReady | (data[PeripheralFirstDataIndex] & PeripheralNibbleMask)),
                    _ => (byte)(PeripheralReady | ((data[PeripheralSecondDataIndex] >> PeripheralDataShift) & PeripheralNibbleMask))
                };
            }
            else if ((direction & PeripheralThMode) != 0)
            {
                pins = (latch & PeripheralThMode) != 0
                    ? (byte)(PeripheralThHigh | (data[PeripheralSecondDataIndex] & PeripheralIdMask))
                    : (byte)(PeripheralThLow | ((data[PeripheralFirstDataIndex] >> PeripheralDataShift) & PeripheralNibbleMask));
            }
            else if (data[PeripheralIdIndex] == PeripheralGunId && latch == PeripheralPinMask)
                pins = data[PeripheralFirstDataIndex];
        }
        _state.PortDataRegisters[index] = (byte)(((latch & direction) | (pins & ~direction)) & PeripheralPinMask);
    }
}
