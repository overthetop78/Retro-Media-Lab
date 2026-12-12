using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class SegaInput
{
    public void lightgun_reset(int port)
    {
        LightGun.ResetAim(input.analog, port, viewportWidth, viewportHeight);
        phasers[port >> 2].Reset();
        justifier.Reset();
    }
    public byte phaser_read(int port)
    {
        bool enabled = (io_reg[15] & (2 << (port >> 1))) != 0;
        enabled &= input.analog[port * 2] >= 0 && input.analog[port * 2] < viewportWidth
            && input.analog[port * 2 + 1] >= 0 && input.analog[port * 2 + 1] < viewportHeight;
        int counter = enabled ? hctab[(int)((z80Cycles + SystemHardware.SmsCycleOffset) % SystemHardware.CyclesPerLine)] : 0;
        short x = input.analog[port * 2];
        byte result = phasers[port >> 2].Read(input.pad[port], x, input.analog[port * 2 + 1], counter, v_counter, enabled, out bool latch);
        if (latch) hvc_latch = (uint)(65536 | ((input.x_offset + x) >> 1));
        return result;
    }
    public byte phaser_1_read() => phaser_read(0);
    public byte phaser_2_read() => phaser_read(4);
    public byte menacer_read() => Menacer.Read(input.pad[4]);
    public byte justifier_read() => justifier.Read(input.pad[justifier.Port]);
    public void justifier_write(byte data, byte mask) => justifier.Write(data, mask);
    public void lightgun_refresh(int port)
    {
        unchecked
        {
            if ((port == unchecked((int)(justifier.Port)))) {
            int rawX = input.analog[port * 2], rawY = input.analog[port * 2 + 1];
            if (rawX < 0 || rawX >= viewportWidth || rawY < 0 || rawY >= viewportHeight)
            {
                if ((hvc_latch & 131072u) != 0) hvc_latch = 0;
                return;
            }
            int y = (unchecked((int)(new ArrayPointer<short>(input.analog, (int)(port) * 2)[(int)(1)])) + input.y_offset);
            if (((y == unchecked((int)(v_counter))) && (y < viewportHeight))) {
            if (((unchecked((int)(io_reg[(int)(5)])) & 128) != 0)) {
            int x = unchecked((int)(new ArrayPointer<short>(input.analog, (int)(port) * 2)[(int)(0)]));
            if ((unchecked((int)(input.system[(int)(1)])) == 3)) {
            if ((unchecked((int)(system_hw)) == 132)) {
            x = ((x * 304) / 320);
            } else {
            x = ((x * 289) / 320);
            }
            }
            if (((unchecked((int)(reg[(int)(11)])) & 8) != 0)) {
            m68k_update_irq(unchecked((uint)(2)));
            }
            if (((unchecked((int)(reg[(int)(0)])) & 2) != 0)) {
            hvc_latch = unchecked((uint)((65536 | (y << 8))));
            } else {
            hvc_latch = unchecked((uint)((131072 | (y << 8))));
            }
            if (((unchecked((int)(reg[(int)(12)])) & 1) != 0)) {
            hvc_latch |= hc_320[WrapCounterIndex((x / 2) + input.x_offset, hc_320.Length)];
            } else {
            hvc_latch |= hc_256[WrapCounterIndex((x / 2) + input.x_offset, hc_256.Length)];
            }
            }
            } else if (((hvc_latch & unchecked((uint)(131072))) != 0)) {
            hvc_latch = unchecked((uint)(0));
            }
            }
        }
    }

    private static int WrapCounterIndex(int value, int length)
    {
        int index = value % length;
        return index < 0 ? index + length : index;
    }
}
