namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static partial class ModemBbaNetwork
{
    internal static partial bool Start();
    internal static partial void Stop();
    internal static partial void WriteModem(byte value);
    internal static partial int ReadModem();
    internal static partial int ModemAvailable();
    internal static partial void ReceiveEthernetFrame(ReadOnlySpan<byte> frame);
}
