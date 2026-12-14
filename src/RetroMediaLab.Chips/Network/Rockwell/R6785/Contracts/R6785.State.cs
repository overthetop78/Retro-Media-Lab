namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private R6785OperatingState _state = R6785OperatingState.Invalid;
    private R6785ConnectionState _connectState = R6785ConnectionState.Disconnected;
    private float _txFifoSize;
    private readonly Queue<byte> RxFifo = new(ReceiveFifoCapacity);
    private int _cyclesPerByte;
    private float _txRxRatio = 1f;
    private ulong _lastDialTime;
    private bool _moduleDownload;
    private uint _savedReg1b;
    private byte _downloadCrc;
}
