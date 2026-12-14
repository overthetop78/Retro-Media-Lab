namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private const int DownloadControlRegister = 0x14;
    public const int RegisterCount = 0x20;
    public const int DspAccessCodeCount = 0x1000;
    private const int MillisecondsPerSecond = 1000;
    private const int ReceiveFifoCapacity = 16;
    private const int ContextVersion = 2;
    private const int Maximum56KReceiveRate = 56000;
    private const int Maximum336ReceiveRate = 33600;
    private const int SelfTestDelayMilliseconds = 50;
    private const int DialPollDelayMilliseconds = 100;
    private const int DialTimeoutMilliseconds = 1000;
    private const int HandshakeStartDelayMilliseconds = 1;
}
