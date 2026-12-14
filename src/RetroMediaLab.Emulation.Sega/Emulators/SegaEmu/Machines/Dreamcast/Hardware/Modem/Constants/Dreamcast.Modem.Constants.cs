using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Network.Rockwell.R6785;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed partial class DreamcastModem
{
    private const uint AddressMask = 0x7ff;
    private const int RegisterShift = 2;
    private const int RegisterBase = 0x100;
    private const int RegisterCount = R6785.RegisterCount;
    private const int ResetRegister = RegisterCount;
    private const int ContextVersion = 1;
    private const ulong NanosecondsPerSecond = 1_000_000_000;
    internal const string UnsupportedDspAccess = "R6785 DSP access not represented: address {0:X}, width {1}.";
}
