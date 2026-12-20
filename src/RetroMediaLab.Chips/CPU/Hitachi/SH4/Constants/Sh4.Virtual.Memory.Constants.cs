using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal static partial class Sh4VirtualMemory
{
    private static readonly OSPlatform OpenBsdPlatform = OSPlatform.Create("OPENBSD");
    private static readonly OSPlatform NetBsdPlatform = OSPlatform.Create("NETBSD");
    private static readonly OSPlatform SwitchPlatform = OSPlatform.Create("SWITCH");
    private static readonly OSPlatform HaikuPlatform = OSPlatform.Create("HAIKU");
}
