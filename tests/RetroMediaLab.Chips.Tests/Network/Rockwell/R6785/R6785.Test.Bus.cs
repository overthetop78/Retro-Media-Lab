using RetroMediaLab.Chips.Network.Rockwell.R6785;

namespace RetroMediaLab.Chips.Tests.Network.Rockwell;
internal sealed class R6785TestBus : IR6785Bus
{
    public int ClockFrequency => 200_000_000;
    public ulong NowTicks { get; set; } = 1;
    public int RequestedTicks { get; private set; }
    public bool Interrupt { get; private set; }
    public bool Connected { get; private set; }
    public Queue<byte> Incoming { get; } = new();
    public List<byte> Outgoing { get; } = [];
    public List<(int Address, int Width)> UnsupportedAccesses { get; } = [];
    public int ExternalResetClears { get; private set; }
    public bool NegotiationCompleted => false;

    public void RequestCallback(int ticks) => RequestedTicks = ticks;
    public void SetInterrupt(bool asserted) => Interrupt = asserted;
    public void SetLineState(bool connected) => Connected = connected;
    public void ConfigureStreams(bool negotiation, bool synchronous)
    {
    }

    public int Read() => Incoming.TryDequeue(out byte value) ? value : -1;
    public void Write(byte value) => Outgoing.Add(value);
    public void ResetDataProtocol()
    {
    }

    public void ResetNegotiation()
    {
    }

    public void EmitTone(byte value)
    {
    }

    public byte DetectTone() => 0;
    public bool TryGetConnectionConfiguration(out byte configuration)
    {
        configuration = 0;
        return false;
    }

    public void NotifySoftwareReset() => ExternalResetClears++;
    public void ReportUnsupportedDspAccess(int address, int width) => UnsupportedAccesses.Add((address, width));
}
