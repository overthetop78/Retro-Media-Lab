using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame;

internal sealed partial class ComputerTvGameBoard
{
    internal void RunFrame()
    {
        if (_stopped) return;
        _cpu.SetInterruptLine(true);
        for (var sample = 0; sample < _audio.Length; sample++)
        {
            _samplePhase += ComputerTvGameBoardConstants.EffectiveCpuClockHz;
            var budget = _samplePhase / ComputerTvGameBoardConstants.SampleRate;
            _samplePhase %= ComputerTvGameBoardConstants.SampleRate;
            _cycleDebt -= budget;
            while (_cycleDebt < 0)
            {
                var elapsed = _cpu.Step();
                _cycleDebt += elapsed;
                _beeperCycles = Math.Max(0, _beeperCycles - elapsed);
            }
            var period = ComputerTvGameBoardConstants.SampleRate * _beeperDivider;
            _beeperPhase = (_beeperPhase + ComputerTvGameBoardConstants.BeeperBaseHz) % period;
            _audio[sample] = _beeperCycles == 0 ? (short)0 :
                _beeperPhase * 2 < period ? ComputerTvGameBoardConstants.BeeperAmplitude : (short)-ComputerTvGameBoardConstants.BeeperAmplitude;
        }
        _video.RunFrame();
    }

    internal void SetInput(byte activeLowInputs) => _input = activeLowInputs;
    internal ReadOnlyMemory<byte> Video => _video.Video;
    internal ReadOnlyMemory<short> Audio => _audio;

    internal void Reset(bool cold)
    {
        _cpu.Reset();
        if (cold) { Array.Clear(_ram); Array.Clear(_videoRam); }
        Array.Clear(_audio);
        _cycleDebt = _samplePhase = _beeperCycles = _beeperPhase = 0;
        _beeperDivider = 1;
        _soundData = 0;
        _input = byte.MaxValue;
        _stopped = false;
        _video.RunFrame();
    }
}
