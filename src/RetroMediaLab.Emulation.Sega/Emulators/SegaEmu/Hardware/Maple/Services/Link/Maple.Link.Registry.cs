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

}

internal abstract partial class MapleLink
{
    private static readonly object LinksLock = new();

    private static readonly LinkedList<MapleLink>[,] Links = CreateLinkTable();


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

}
