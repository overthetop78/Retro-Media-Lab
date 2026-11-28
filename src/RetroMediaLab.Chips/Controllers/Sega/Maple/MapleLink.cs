using System.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal abstract partial class MapleLink
{
    private static readonly object LinksLock = new();
    private static readonly LinkedList<MapleLink>[,] Links = CreateLinkTable();
    private static bool _gameStarted;
    private static event Action<MapleLinkEvent>? GameEvent;
    private static Func<bool> _usePhysicalVmuMemory = null!;
    private static Action<Action> _runOnEmulationThread = null!;

    private static LinkedList<MapleLink>[,] CreateLinkTable()
    {
        var links = new LinkedList<MapleLink>[4, 2];
        for (int bus = 0; bus < links.GetLength(0); bus++)
        {
            for (int port = 0; port < links.GetLength(1); port++)
                links[bus, port] = new LinkedList<MapleLink>();
        }
        return links;
    }

    internal static void BindHost(Func<bool> usePhysicalVmuMemory, Action<Action> runOnEmulationThread)
    {
        _usePhysicalVmuMemory = usePhysicalVmuMemory;
        _runOnEmulationThread = runOnEmulationThread;
    }

    internal static void Notify(MapleLinkEvent kind)
    {
        if (kind == MapleLinkEvent.Start)
            _gameStarted = true;
        else if (kind == MapleLinkEvent.Terminate)
            _gameStarted = false;
        GameEvent?.Invoke(kind);
    }

    protected static bool UsePhysicalVmuMemory => _usePhysicalVmuMemory();

    protected static void RunOnEmulationThread(Action action) => _runOnEmulationThread(action);

    protected static void Listen(Action<MapleLinkEvent> listener) => GameEvent += listener;

    protected static void Unlisten(Action<MapleLinkEvent> listener) => GameEvent -= listener;

    internal nuint ActiveLinkCount(int bus)
    {
        nuint count = 0;
        if (bus >= 0 && bus < Links.GetLength(0))
        {
            lock (LinksLock)
            {
                for (int port = 0; port < Links.GetLength(1); port++)
                {
                    if (ReferenceEquals(Links[bus, port].First?.Value, this))
                        ++count;
                }
            }
        }
        return count;
    }

    protected static bool IsGameStarted => _gameStarted;

    protected void RegisterLink(int bus, int port)
    {
        if (bus >= 0 && bus < Links.GetLength(0) && port >= 0 && port < Links.GetLength(1))
        {
            if (Bus != bus)
            {
                Bus = bus;
                Ports = 0;
            }
            Ports |= 1u << port;
            lock (LinksLock)
                Links[bus, port].AddFirst(this);
        }
    }

    protected void UnregisterLink(int bus, int port)
    {
        if (bus >= 0 && bus < Links.GetLength(0) && port >= 0 && port < Links.GetLength(1))
        {
            if (Bus != bus)
            {
                Bus = -1;
                Ports = 0;
            }
            else
                Ports &= ~(1u << port);

            lock (LinksLock)
            {
                LinkedList<MapleLink> links = Links[bus, port];
                LinkedListNode<MapleLink>? node = links.First;
                while (node is not null)
                {
                    LinkedListNode<MapleLink>? next = node.Next;
                    if (ReferenceEquals(node.Value, this))
                        links.Remove(node);
                    node = next;
                }
            }
        }
    }

    internal static bool AnyStorageEnabled()
    {
        lock (LinksLock)
        {
            foreach (LinkedList<MapleLink> list in Links)
            {
                if (list.First?.Value.StorageEnabled == true)
                    return true;
            }
        }
        return false;
    }
}

internal abstract partial class BaseMapleLink
{
    protected BaseMapleLink(bool storageSupported)
    {
        StorageSupported = storageSupported;
        Listen(EventHandler);
        if (IsGameStarted)
            VmuStorage = storageSupported && UsePhysicalVmuMemory;
    }

    public virtual void Dispose() => Unlisten(EventHandler);

    protected virtual void GameStarted()
    {
        VmuStorage = StorageSupported && UsePhysicalVmuMemory && IsConnected;
    }

    private void EventHandler(MapleLinkEvent kind)
    {
        switch (kind)
        {
            case MapleLinkEvent.Start:
                GameStarted();
                break;
            case MapleLinkEvent.Terminate:
                GameTermination();
                break;
            case MapleLinkEvent.LoadState:
                if (VmuStorage)
                {
                    Trace.TraceWarning("State loaded but VMU has storage enabled");
                    DisableStorage();
                }
                break;
        }
    }

    protected void DisableStorage()
    {
        if (!VmuStorage)
            return;
        VmuStorage = false;
        if (IsGameStarted)
        {
            int bus = Bus;
            uint ports = Ports;
            RunOnEmulationThread(() =>
            {
                if (bus != -1 && (ports & 1) != 0)
                    MapleInterface.ReconnectDevice(bus, 0);
                if (bus != -1 && (ports & 2) != 0)
                    MapleInterface.ReconnectDevice(bus, 1);
            });
        }
    }

    internal override bool StorageEnabled
    {
        get
        {
            if (!IsConnected)
                return false;
            if (!IsGameStarted)
                return StorageSupported && UsePhysicalVmuMemory;
            return VmuStorage;
        }
    }

    internal override bool HandleGetLastError(in MapleMessage message) => true;
}
