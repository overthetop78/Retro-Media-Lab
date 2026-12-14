using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.Diagnostics;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract partial class MapleLink
{
    internal abstract bool Send(in MapleMessage message);


    internal abstract bool SendReceive(in MapleMessage request, out MapleMessage reply);


    internal abstract bool HandleGetLastError(in MapleMessage message);


    internal abstract bool StorageEnabled { get; }


    internal abstract bool IsConnected { get; }


    protected int Bus = -1;

    protected uint Ports;

}

internal abstract partial class MapleLink
{
    private static event Action<MapleLinkEvent>? GameEvent;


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
