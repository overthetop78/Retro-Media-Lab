namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    public void SendFrame(ReadOnlySpan<byte> frame) => _host.Transport?.ReceiveEthernetFrame(frame);

}
