using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Network.Rockwell.R6785;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed partial class DreamcastModem
{
    private const uint CountryUsa = 2;
    private const uint MakerRockwell = 1;
    private const uint Type336K = 0;
    private const string First33600Game = "HDR-0113";
    private const string Second33600Game = "HDR-0091";
    private const byte CompatibilityConfiguration = 0xce;
    private static readonly uint[] ModemId = [CountryUsa, (MakerRockwell << 4) | Type336K];
}
