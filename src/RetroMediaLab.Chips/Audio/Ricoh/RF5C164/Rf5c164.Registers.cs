using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Audio.Ricoh.RF5C164;

public sealed partial class Rf5c164
{
    private void pcm_write(uint address, byte data, uint cycles)
    {
        unchecked
        {
            int elapsed = (int)(cycles - pcm.cycles);
            if (elapsed > 0)
                pcm_run((uint)(((ulong)elapsed + ClockRatio - 1) / ClockRatio));
            if (address >= 0x1000)
            {
                pcm.bank[(int)(address & 0xfff)] = data;
                return;
            }
            chan_t channel = pcm.chan[pcm.index];
            switch (address)
            {
                case 0: channel.env = data; return;
                case 1: channel.pan = data; return;
                case 2: channel.fd.Low = data; return;
                case 3: channel.fd.High = data; return;
                case 4: channel.ls.Low = data; return;
                case 5: channel.ls.High = data; return;
                case 6:
                    channel.st = (uint)data << 19;
                    if ((pcm.status & (1 << pcm.index)) == 0) channel.addr = channel.st;
                    return;
                case 7:
                    if ((data & 0x40) != 0) pcm.index = (byte)(data & 7);
                    else pcm.bank = new ArrayPointer<byte>(pcm.ram, (data & 15) << 12);
                    pcm.enabled = (byte)(data & 0x80);
                    return;
                case 8:
                    pcm.status = (byte)~data;
                    if ((data & 1) != 0) pcm.chan[0].addr = pcm.chan[0].st;
                    if ((data & 2) != 0) pcm.chan[1].addr = pcm.chan[1].st;
                    if ((data & 4) != 0) pcm.chan[2].addr = pcm.chan[2].st;
                    if ((data & 8) != 0) pcm.chan[3].addr = pcm.chan[3].st;
                    if ((data & 16) != 0) pcm.chan[4].addr = pcm.chan[4].st;
                    if ((data & 32) != 0) pcm.chan[5].addr = pcm.chan[5].st;
                    if ((data & 64) != 0) pcm.chan[6].addr = pcm.chan[6].st;
                    if ((data & 128) != 0) pcm.chan[7].addr = pcm.chan[7].st;
                    return;
            }
        }
    }

    private byte pcm_read(uint address, uint cycles)
    {
        unchecked
        {
            int elapsed = (int)(cycles - pcm.cycles);
            if (elapsed > 0)
                pcm_run((uint)(((ulong)elapsed + ClockRatio - 1) / ClockRatio));
            if (address >= 0x1000) return pcm.bank[(int)(address & 0xfff)];
            if (address >= 0x10 && address < 0x20)
            {
                int index = (int)((address >> 1) & 7);
                int shift = (address & 1) != 0 ? 19 : 11;
                return (byte)(pcm.chan[index].addr >> shift);
            }
            return 0xff;
        }
    }
}
