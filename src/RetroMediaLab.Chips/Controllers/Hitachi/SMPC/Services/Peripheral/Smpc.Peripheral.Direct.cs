namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    public byte ExternalLatchEnable => (byte)(_state.ExternalLatchEnable
        & (((_state.IoSelect & Port1SelectBit) == 0 || (_state.DataDirection[0] & PeripheralThMode) == 0 ? Port1SelectBit : 0)
        | ((_state.IoSelect & Port2SelectBit) == 0 || (_state.DataDirection[1] & PeripheralThMode) == 0 ? Port2SelectBit : 0)));

    private void UpdateDirectPort(int index)
    {
        var port = index == 0 ? _bus.Port1 : _bus.Port2;
        ReadOnlySpan<byte> data = port.Data;
        bool direct = (_state.IoSelect & (1 << index)) != 0;
        byte direction = direct ? _state.DataDirection[index] : (byte)0;
        byte latch = direct ? _state.PortDataLatches[index] : (byte)0;
        byte pins = PeripheralPinMask;
        if (data[0] != PeripheralDisconnected)
        {
            pins = data[0] switch
            {
                PeripheralGunHeader when data[1] == PeripheralGunId => PeripheralDigitalPins,
                PeripheralSingle => data[1] switch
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
                    PeripheralThreeWireMode => (byte)(PeripheralReady | PeripheralIdentifyMask | (data[3] & PeripheralStartMask)),
                    PeripheralTrMode => (byte)(PeripheralReady | ((data[2] >> PeripheralDataShift) & PeripheralNibbleMask)),
                    PeripheralThMode => (byte)(PeripheralReady | (data[2] & PeripheralNibbleMask)),
                    _ => (byte)(PeripheralReady | ((data[3] >> PeripheralDataShift) & PeripheralNibbleMask))
                };
            }
            else if ((direction & PeripheralThMode) != 0)
            {
                pins = (latch & PeripheralThMode) != 0
                    ? (byte)(PeripheralThHigh | (data[3] & PeripheralIdMask))
                    : (byte)(PeripheralThLow | ((data[2] >> PeripheralDataShift) & PeripheralNibbleMask));
            }
            else if (data[1] == PeripheralGunId && latch == PeripheralPinMask)
                pins = data[2];
        }
        _state.PortDataRegisters[index] = (byte)(((latch & direction) | (pins & ~direction)) & PeripheralPinMask);
    }
}
