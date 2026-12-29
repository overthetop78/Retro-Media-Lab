using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Interfaces;
using RetroMediaLab.Chips.Video.Mitsubishi.M58741P.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame;

internal sealed partial class ComputerTvGameBoard
{
    byte IM58710SBus.ReadMemory(ushort address) => address switch
    {
        < 0x1000 => _rom[address],
        >= 0x4000 and <= 0x40ff => _ram[address & 0xff],
        0x6000 => _input,
        // La console domestique n'a pas de monnayeur : l'autorisation de jeu
        // reste active pour le programme arcade utilisé comme référence.
        0xa000 => 0xfb,
        _ => byte.MaxValue
    };

    void IM58710SBus.WriteMemory(ushort address, byte value)
    {
        if (address is >= 0x4000 and <= 0x40ff) _ram[address & 0xff] = value;
        else if (address >= 0xc000) _video.Write(address, value);
        else if (address == 0x8000) WriteSound(value);
    }

    byte IM58710SBus.ReadPort(byte port) => byte.MaxValue;
    void IM58710SBus.WritePort(byte port, byte value) { }
    byte IM58741PMemory.ReadVideoByte(int address) => _videoRam[address];
    void IM58741PMemory.WriteVideoByte(int address, byte value) => _videoRam[address] = value;

    private void WriteSound(byte value)
    {
        if ((value & 0x80) != 0)
        {
            if ((value & ~_soundData & 8) != 0)
                _beeperCycles = ComputerTvGameBoardConstants.BeeperDurationCycles;
            _beeperDivider = (value & 7) + 1;
        }
        _soundData = value;
    }
}
