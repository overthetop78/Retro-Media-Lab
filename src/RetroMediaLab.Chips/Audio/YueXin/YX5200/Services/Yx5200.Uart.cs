using RetroMediaLab.Chips.Audio.YueXin.YX5200.Constants;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;

public sealed partial class Yx5200
{
    private byte _rxCycle;
    private byte _rxCounter;
    private readonly byte[] _rxBuffer = new byte[Yx5200UartConstants.FrameLength];

}
