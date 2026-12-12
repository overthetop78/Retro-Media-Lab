namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class WayPlay
{


    internal byte Latch;

    internal bool IsDisabled =>
        (Latch & DisabledBit) != 0;

    internal int SelectedController =>
        Latch & ControllerMask;

    internal void Reset()
    {
        Latch = 0;
    }

    internal byte ReadPrimary(
        Gamepad[] controllers,
        ReadOnlySpan<byte> devices,
        ReadOnlySpan<ushort> buttons,
        uint cycles)
    {
        if (IsDisabled)
            return DisabledResponse;

        if (devices[SelectedController] == (byte)SegaInputDeviceType.None)
            return DisconnectedResponse;

        return controllers[Latch].Read(
            buttons[Latch], cycles);
    }

    internal byte ReadSecondary()
    {
        return SecondaryResponse;
    }

    internal void WritePrimary(
        Gamepad[] controllers,
        ReadOnlySpan<byte> devices,
        byte data,
        byte mask,
        uint cycles)
    {
        int index = SelectedController;

        controllers[index].Write(
            data,
            mask,
            (SegaInputDeviceType)devices[index],
            cycles);
    }

    internal void WriteSecondary(byte data, byte mask)
    {
        data |= unchecked((byte)~mask);

        if ((data & ControllerMask) == 0)
        {
            Latch = (byte)(
                (data >> SelectionShift) & SelectionMask);
        }
    }
}
