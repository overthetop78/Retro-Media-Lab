namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public interface IR6785Bus
{
    int ClockFrequency { get; }

    ulong NowTicks { get; }

    void RequestCallback(int ticks);
    void SetInterrupt(bool asserted);
    void SetLineState(bool connected);
    void ConfigureStreams(bool negotiation, bool synchronous);
    int Read();
    void Write(byte value);
    void ResetDataProtocol();
    bool NegotiationCompleted { get; }

    void ResetNegotiation();
    void EmitTone(byte value);
    byte DetectTone();
    bool TryGetConnectionConfiguration(out byte configuration);
    void NotifySoftwareReset();
    void ReportUnsupportedDspAccess(int address, int width);
}
