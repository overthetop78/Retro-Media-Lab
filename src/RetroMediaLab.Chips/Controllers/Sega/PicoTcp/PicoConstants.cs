namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal static class PicoConstants
{
    internal const int Ipv4Size = 4;
    internal const int Ipv6Size = 16;
    internal const int EthernetSize = 6;
    internal const int TransportSize = 8;
    internal const int Ieee802154ExtendedSize = 8;
    internal const int Ieee802154ShortSize = 2;

    private static ulong _tick;

    internal static ulong Tick
    {
        get => Volatile.Read(ref _tick);
        set => Volatile.Write(ref _tick, value);
    }

    internal const int ArpMaxRate = 1;
    internal const int ArpInterval = 1000;
    internal const uint Ipv4Any = 0;
    internal const uint Ipv4Broadcast = uint.MaxValue;
    internal const ushort Ieee802154Broadcast = ushort.MaxValue;

#if PICO_SUPPORT_IPV6
    internal static ReadOnlySpan<byte> Ipv6Any => [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
#endif

    internal static uint Hash(ReadOnlySpan<byte> buffer)
    {
        uint hash = 5381;
        foreach (byte value in buffer)
            hash = unchecked(((hash << 5) + hash) + value);
        return hash;
    }
}
