namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;

public sealed partial class Smpc
{
    internal byte ExternalLatchEnable => (byte)(_state.ExternalLatchEnable
        & (((_state.DataDirection[0] & PeripheralThMode) == 0 ? 1 : 0)
        | ((_state.DataDirection[1] & PeripheralThMode) == 0 ? 2 : 0)));
    internal ReadOnlySpan<byte> Port1Data => _bus.Port1.Data;

    private void UpdateDirectPort(int index)
    {
        var port = index == 0 ? _bus.Port1 : _bus.Port2;
        ReadOnlySpan<byte> data = port.Data;
        byte direction = _state.DataDirection[index];
        byte latch = _state.PortDataLatches[index];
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
