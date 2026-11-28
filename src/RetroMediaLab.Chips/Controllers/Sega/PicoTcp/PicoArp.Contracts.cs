namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed unsafe partial class PicoArp
{
    internal const byte Reachable = 0;
    internal const byte Permanent = 1;
    internal const byte Stale = 2;
    internal const byte Query = 0;
    internal const byte Probe = 1;
    internal const byte Announce = 2;
    internal const int Conflict = 0;
    internal const int ConflictProbe = 1;

    internal partial int Receive(PicoFrame* frame);
    internal partial PicoEth* Get(PicoFrame* frame);
    internal partial int Request(PicoDevice device, PicoIp4* destination, byte type);
    internal partial PicoEth* Lookup(PicoIp4* destination);
    internal partial PicoIp4* ReverseLookup(PicoEth* destination);
    internal partial int CreateEntry(byte* hardwareAddress, PicoIp4 address, PicoDevice device);
    internal partial int GetNeighbors(PicoDevice device, PicoIp4* neighbors, int maxLength);
    internal partial void RegisterIpConflict(PicoIp4* address, PicoEth* mac, Action<int>? callback);
    internal partial void Postpone(PicoFrame* frame);
    internal partial void Initialize();
    internal partial void Deinitialize();
}
