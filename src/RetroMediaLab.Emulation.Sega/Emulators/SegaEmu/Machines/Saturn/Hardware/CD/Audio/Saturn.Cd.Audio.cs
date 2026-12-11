using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Audio;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Audio;

internal sealed partial class SaturnCdAudio
{

    private readonly bool _sectorBuffered;
    private readonly Action<bool> _setAudioPlaying;
    private readonly Action<int> _setTiming;
    private readonly byte[] _cdda = new byte[2 * 75 * 2352];
    private int _cddaNextIn;
    private int _cddaBytesLeft;
    private const int Scsp2CddaSectorSize = 2352;
    private const int Scsp2CddaNumBuffers = 3;
    private const int Scsp2CddaDelaySamples = 100;
    private readonly byte[] _scsp2Cdda = new byte[Scsp2CddaNumBuffers * Scsp2CddaSectorSize];
    private volatile int _scsp2CddaNextIn;
    private volatile int _scsp2CddaNextOut;
    private int _scsp2CddaDelay;
    private int _pendingReadBytes;

    public SaturnCdAudio(bool sectorBuffered, Action<bool> setAudioPlaying, Action<int> setTiming)
    {
        _sectorBuffered = sectorBuffered;
        _setAudioPlaying = setAudioPlaying;
        _setTiming = setTiming;
        Clear();
    }

}
