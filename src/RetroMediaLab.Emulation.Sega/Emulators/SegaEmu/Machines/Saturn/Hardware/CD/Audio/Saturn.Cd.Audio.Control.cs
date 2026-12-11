using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Audio;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Audio;

internal sealed partial class SaturnCdAudio
{
    public void Clear()
    {
        _pendingReadBytes = 0;
        if (_sectorBuffered)
        {
            _scsp2CddaNextIn = 0;
            _scsp2CddaNextOut = 0;
            _scsp2CddaDelay = Scsp2CddaDelaySamples;
        }
        else
        {
            _cddaNextIn = 0;
            _cddaBytesLeft = 0;
        }
    }

}
