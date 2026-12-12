namespace RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions;

internal static partial class SegaInputTopology
{
    internal const int PhysicalPorts = 2;
    internal const int AdapterPorts = 4;
    internal const int MaximumPlayers = 8;
    internal const int SaturnAdapterPorts = 6, SaturnMaximumPlayers = PhysicalPorts * SaturnAdapterPorts;
    internal const int PhysicalParent = -1;
    internal const int JCartParent = -2;
    internal const int JCartPorts = 2;
    internal const int AdapterFirstPort = PhysicalPorts;
    internal const int JCartFirstPort = AdapterFirstPort + PhysicalPorts * AdapterPorts;
    internal const int JustifierFirstPort = JCartFirstPort + JCartPorts;
    private const int IntegratedControllerCount = 1;
    private const int SecondJustifierSocket = 1;
}
