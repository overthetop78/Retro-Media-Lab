namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal enum MapleLinkEvent
{
    LoadState,
    Start,
    Terminate
}

internal abstract partial class MapleLink
{
    internal abstract bool Send(in MapleMessage message);

    internal abstract bool SendReceive(in MapleMessage request, out MapleMessage reply);

    internal abstract bool HandleGetLastError(in MapleMessage message);

    internal abstract bool StorageEnabled { get; }

    internal abstract bool IsConnected { get; }

    internal static MapleLink? GetMapleLink(uint bus, uint port)
    {
        if (bus >= (uint)Links.GetLength(0) || port >= (uint)Links.GetLength(1))
            return null;

        lock (LinksLock)
        {
            LinkedList<MapleLink> list = Links[bus, port];
            return list.First?.Value;
        }
    }

    protected int Bus = -1;
    protected uint Ports;
}

internal abstract partial class BaseMapleLink : MapleLink, IDisposable
{
    protected virtual void GameTermination()
    {
    }

    protected readonly bool StorageSupported;
    protected bool VmuStorage;
}
