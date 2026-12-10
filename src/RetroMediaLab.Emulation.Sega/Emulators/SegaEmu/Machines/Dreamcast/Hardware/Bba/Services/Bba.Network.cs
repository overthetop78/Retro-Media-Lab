namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    public void ConfigureMacAddress(ReadOnlySpan<byte> address)
    {
        if (!address.IsEmpty && (address.Length != 6 || (address[0] & 1) != 0 || !address.ContainsAnyExcept((byte)0)))
            throw new ArgumentException("A nonzero unicast Ethernet address is required.", nameof(address));
        _macAddress = address.IsEmpty ? null : address.ToArray();
    }

}
