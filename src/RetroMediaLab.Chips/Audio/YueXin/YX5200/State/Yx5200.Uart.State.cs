
namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private byte _rxCycle;
    private byte _rxCounter;
    private readonly byte[] _rxBuffer = new byte[Yx5200UartConstants.FrameLength];

    private readonly Queue<byte> _txBytes = new();
    private readonly bool _transmitConnected;
    private readonly int _transmitBufferLimit;
    private byte _txByte;
    private byte _txCycle;
}
