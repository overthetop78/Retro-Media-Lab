

namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;


public sealed partial class Smpc
{

    internal byte ExternalLatchEnable => _state.ExternalLatchEnable;
    internal ReadOnlySpan<byte> Port1Data => _connections.Port1.Data;

    private static byte DoThMode(byte value, SmpcState.PortData port)
    {
        switch (value & 0x40)
        {
            case 0x40: return (byte)(0x70 | (port.Data[3] & 0x0C));
            case 0x00: return (byte)(0x30 | ((port.Data[2] >> 4) & 0x0F));
        }
        return 0;
    }
}
