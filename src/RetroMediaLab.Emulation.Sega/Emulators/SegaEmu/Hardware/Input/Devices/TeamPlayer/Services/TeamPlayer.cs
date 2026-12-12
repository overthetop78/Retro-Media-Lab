namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class TeamPlayer
{

    internal byte State;
    internal byte Counter;

    internal readonly byte[] Table =
        new byte[TableSize];

    internal void Initialize(
        int port,
        ReadOnlySpan<byte> devices)
    {
        int index = 0;
        Array.Fill(Table, NoDataEntry);

        for (int i = 0; i < ControllerCount; i++)
        {
            int pad = port * ControllerCount + i;
            if (devices[pad] == (byte)SegaInputDeviceType.None)
                continue;
            byte encoded = (byte)(pad << 4);

            Table[index++] = encoded;
            Table[index++] = (byte)(encoded | 4);

            if (devices[pad] !=
                (byte)SegaInputDeviceType.Pad3Buttons)
            {
                Table[index++] = (byte)(encoded | 8);
            }
        }
    }

    internal void Reset()
    {
        State = Th | Tr;
        Counter = 0;
    }

    internal byte Read(
        int port,
        ReadOnlySpan<byte> devices,
        ReadOnlySpan<ushort> buttons)
    {
        int handshake = (State & Tr) >> 1;

        if (Counter == 0)
            return (byte)(handshake | 3);

        if (Counter == 1)
            return (byte)(handshake | NibbleMask);

        if (Counter < DevicePhase)
            return (byte)handshake;

        if (Counter < DataPhase)
        {
            int device =
                port * ControllerCount +
                Counter - DevicePhase;

            return (byte)(handshake | (devices[device] & NibbleMask));
        }

        int index = Counter - DataPhase;

        if ((uint)index >= Table.Length)
            return (byte)(handshake | NibbleMask);

        byte entry = Table[index];
        if (entry == NoDataEntry)
            return (byte)(handshake | NibbleMask);
        int pad = entry >> 4;
        int shift = entry & NibbleMask;

        int result = ~(buttons[pad] >> shift) & NibbleMask;

        return (byte)(handshake | result);
    }

    internal void Write(byte data, byte mask)
    {
        byte state = (byte)(
            (State & ~mask) | (data & mask));

        if ((state & Th) != 0)
        {
            Counter = 0;
        }
        else if (((State ^ state) & (Th | Tr)) != 0)
        {
            Counter = unchecked((byte)(Counter + 1));
        }

        State = state;
    }
}
