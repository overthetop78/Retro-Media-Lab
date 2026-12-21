namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract partial class MapleLink(MapleLinkRegistry registry)
{
    protected MapleMachine Machine => registry.Machine;
    protected bool UsePhysicalVmuMemory => registry.UsePhysicalVmuMemory;
    protected bool IsGameStarted => registry.IsGameStarted;
    protected void RunOnEmulationThread(Action action) => registry.RunOnEmulationThread(action);
    protected void Listen(Action<MapleLinkEvent> listener) => registry.Listen(listener);
    protected void Unlisten(Action<MapleLinkEvent> listener) => registry.Unlisten(listener);
    internal nuint ActiveLinkCount(int bus) => registry.ActiveLinkCount(this, bus);
    protected void RegisterLink(int bus, int port) => registry.RegisterLink(this, bus, port);
    protected void UnregisterLink(int bus, int port) => registry.UnregisterLink(this, bus, port);
    internal abstract bool Send(in MapleMessage message);
    internal abstract bool SendReceive(in MapleMessage request, out MapleMessage reply);
    internal abstract bool HandleGetLastError(in MapleMessage message);
    internal abstract bool StorageEnabled { get; }
    internal abstract bool IsConnected { get; }
    internal int Bus = -1;
    internal uint Ports;
}