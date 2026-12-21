namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed class MapleLinkRegistry(MapleMachine machine)
{
    internal MapleMachine Machine { get; } = machine;
    private readonly object Gate = new();
    private readonly LinkedList<MapleLink>[,] Links = CreateLinkTable();
    private event Action<MapleLinkEvent>? GameEvent;
    private Func<bool> _usePhysicalVmuMemory = null!;
    private Action<Action> _runOnEmulationThread = null!;
    internal bool IsGameStarted { get; private set; }
    internal bool UsePhysicalVmuMemory => _usePhysicalVmuMemory();
    internal void RunOnEmulationThread(Action action) => _runOnEmulationThread(action);
    internal void BindHost(Func<bool> usePhysicalVmuMemory, Action<Action> runOnEmulationThread)
    {
        _usePhysicalVmuMemory = usePhysicalVmuMemory;
        _runOnEmulationThread = runOnEmulationThread;
    }
    internal void Listen(Action<MapleLinkEvent> listener) => GameEvent += listener;
    internal void Unlisten(Action<MapleLinkEvent> listener) => GameEvent -= listener;
    internal void Notify(MapleLinkEvent kind)
    {
        if (kind == MapleLinkEvent.Start) IsGameStarted = true;
        else if (kind == MapleLinkEvent.Terminate) IsGameStarted = false;
        GameEvent?.Invoke(kind);
    }
    internal MapleLink? GetMapleLink(uint bus, uint port)
    {
        if (bus >= (uint)Links.GetLength(0) || port >= (uint)Links.GetLength(1)) return null;
        lock (Gate) return Links[bus, port].First?.Value;
    }
    internal nuint ActiveLinkCount(MapleLink link, int bus)
    {
        nuint count = 0;
        if (bus >= 0 && bus < Links.GetLength(0))
            lock (Gate)
                for (int port = 0; port < Links.GetLength(1); port++)
                    if (ReferenceEquals(Links[bus, port].First?.Value, link)) ++count;
        return count;
    }
    internal void RegisterLink(MapleLink link, int bus, int port)
    {
        if (bus < 0 || bus >= Links.GetLength(0) || port < 0 || port >= Links.GetLength(1)) return;
        if (link.Bus != bus) { link.Bus = bus; link.Ports = 0; }
        link.Ports |= 1u << port;
        lock (Gate) Links[bus, port].AddFirst(link);
    }
    internal void UnregisterLink(MapleLink link, int bus, int port)
    {
        if (bus < 0 || bus >= Links.GetLength(0) || port < 0 || port >= Links.GetLength(1)) return;
        if (link.Bus != bus) { link.Bus = -1; link.Ports = 0; }
        else link.Ports &= ~(1u << port);
        lock (Gate)
        {
            LinkedList<MapleLink> links = Links[bus, port];
            LinkedListNode<MapleLink>? node = links.First;
            while (node is not null)
            {
                var next = node.Next;
                if (ReferenceEquals(node.Value, link)) links.Remove(node);
                node = next;
            }
        }
    }
    internal bool AnyStorageEnabled()
    {
        lock (Gate)
            foreach (LinkedList<MapleLink> list in Links)
                if (list.First?.Value.StorageEnabled == true) return true;
        return false;
    }
    private static LinkedList<MapleLink>[,] CreateLinkTable()
    {
        var links = new LinkedList<MapleLink>[4, 2];
        for (int bus = 0; bus < links.GetLength(0); bus++)
            for (int port = 0; port < links.GetLength(1); port++) links[bus, port] = new();
        return links;
    }
}