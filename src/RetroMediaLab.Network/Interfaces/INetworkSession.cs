namespace RetroMediaLab.Network.Interfaces;

public delegate int EthernetFrameOutput(ReadOnlySpan<byte> frame);

public interface INetworkSession : IDisposable
{
    bool Start();
    void Stop();
    void WriteModem(byte value);
    int ReadModem();
    int ModemAvailable();
    void ReceiveEthernetFrame(ReadOnlySpan<byte> frame);
}
