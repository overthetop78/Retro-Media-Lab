using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware.CD;
public sealed partial class Cdd : IDisposable
{
    private void cdd_read_subcode() => ReadSubcode();
    private void SeekSubcode(int offset) => _subchannelLba = offset / 96;
    private void ReadSubcode()
    {
        Span<byte> subcode = stackalloc byte[96];
        subcode.Clear();
        _media?.ReadSubchannel(_subchannelLba++, subcode);
        scd_regs[0x68 >> 1].Low = (byte)((scd_regs[0x68 >> 1].Low + 98) & 0x7e);
        int index = (scd_regs[0x68 >> 1].Low + 0x100) >> 1;
        for (int i = 0; i < 96; i += 2)
        {
            int code = 0;
            for (int j = 0; j < 8; j++)
            {
                int bits = (subcode[j * 12 + i / 8] >> (6 - (i & 6))) & 3;
                code |= (bits & 1) << (7 - j);
                code |= (bits >> 1) << (15 - j);
            }

            scd_regs[index].Word = (ushort)code;
            index = (index + 1) & 0xbf;
        }

        if ((scd_regs[0x32 >> 1].Low & 0x40) != 0)
        {
            pending |= 1 << 6;
            s68k_update_irq((uint)((pending & scd_regs[0x32 >> 1].Low) >> 1));
        }
    }
}
