namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed unsafe partial class PicoFragments
{
    internal partial void ProcessIpv6(byte* fragmentHeader, PicoFrame* frame, byte protocol);
    internal partial void ProcessIpv4(PicoIpv4Header* header, PicoFrame* frame, byte protocol);
    internal partial void Deinitialize();
}
