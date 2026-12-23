namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    public void ConfigureMacAddress(ReadOnlySpan<byte> address)
    {
        if (!address.IsEmpty && (address.Length != EthernetAddressLength || (address[0] & 1) != 0 || !address.ContainsAnyExcept((byte)0)))
            throw new ArgumentException(DreamcastNetworkDiagnostics.MacUnicastRequired, nameof(address));
        _macAddress = address.IsEmpty ? null : address.ToArray();
    }

}
