using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Drive;

internal sealed partial class SaturnCdDrive
{

    private static byte RotateRight(byte value) => unchecked((byte)((value >> 1) | (value << 7)));

    private static void MakeRingData(Span<byte> buffer)
    {
        ushort lfsr = 1;
        for (int i = 12; i < 2352; i++)
        {
            byte data = (i & 1) != 0 ? (byte)0x59 : (byte)0xA8;
            for (int j = 0; j < 8; j++)
            {
                data ^= (byte)(lfsr & 1);
                data = RotateRight(data);
                uint feedback = (uint)((lfsr >> 1) ^ lfsr);
                lfsr |= unchecked((ushort)(feedback << 15));
                lfsr >>= 1;
            }
            buffer[i - 12] = data;
        }
    }
}
