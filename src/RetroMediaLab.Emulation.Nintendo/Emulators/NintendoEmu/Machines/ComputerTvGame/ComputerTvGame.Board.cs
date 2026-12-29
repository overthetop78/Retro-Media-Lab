using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Interfaces;
using RetroMediaLab.Chips.Video.Mitsubishi.M58741P.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants;
using MitsubishiCpu = RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Services.M58710S;
using MitsubishiVideo = RetroMediaLab.Chips.Video.Mitsubishi.M58741P.Services.M58741P;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame;

/// <summary>Carte CTG-HC10 : possède les mémoires et raccorde les deux circuits Mitsubishi.</summary>
/// <remarks>Le programme Computer Othello sert de référence compatible, sans être identifié comme dump domestique.</remarks>
internal sealed partial class ComputerTvGameBoard : IM58710SBus, IM58741PMemory
{
    private readonly byte[] _rom = new byte[ComputerTvGameBoardConstants.RomSize];
    private readonly byte[] _ram = new byte[ComputerTvGameBoardConstants.RamSize];
    private readonly byte[] _videoRam = new byte[ComputerTvGameBoardConstants.VideoRamSize];
    private readonly short[] _audio = new short[ComputerTvGameBoardConstants.SamplesPerFrame];
    private readonly MitsubishiCpu _cpu;
    private readonly MitsubishiVideo _video;
    private byte _input = byte.MaxValue, _soundData;
    private int _cycleDebt, _samplePhase, _beeperCycles, _beeperDivider = 1, _beeperPhase;
    private bool _stopped;

    internal ComputerTvGameBoard(ReadOnlySpan<byte> program)
    {
        if (program.Length != ComputerTvGameBoardConstants.ProgramSize)
            throw new ArgumentException(nameof(program));
        Array.Fill(_rom, byte.MaxValue);
        program.CopyTo(_rom);
        _cpu = new MitsubishiCpu(this);
        _video = new MitsubishiVideo(this);
        _video.RunFrame();
    }
}
