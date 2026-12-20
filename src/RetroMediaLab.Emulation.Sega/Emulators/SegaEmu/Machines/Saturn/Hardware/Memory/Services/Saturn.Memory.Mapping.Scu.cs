using RetroMediaLab.Chips.Video.Sega.VDP1;
using RetroMediaLab.Chips.Video.Sega.VDP2;
using RetroMediaLab.Chips.Controllers.Yamaha.SCU;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
public sealed partial class SaturnMemory
{
    private Span<byte> GetScuDmaBuffer(Peripherals peripherals, uint address, byte memoryType)
    {

        uint page = (address & 0x1FF80000) >> 19;
        switch (memoryType)
        {
            case 0x12:
                switch (page)
                {
                    case 0x05C00000 >> 19: return peripherals.Vdp1.Ram.AsSpan((int)(address & 0x7FFFF));
                    case 0x05E00000 >> 19:
                    case 0x05E80000 >> 19: return peripherals.Vdp2.DmaRam[(int)(address & 0x7FFFF)..];
                    default: return default;
                }
            case 0x22:
                peripherals.SynchronizeSound?.Invoke();
                return peripherals.SoundChip is { } sound ? sound.DmaSoundRam[(int)(address & 0x7FFFF)..] : default;
            case 0x23: return peripherals.Vdp2.DmaColorRam[(int)(address & 0xFFF)..];
            case 0x24:
                if (page == (0x00200000 >> 19))
                    return DmaLowWram[(int)(address & 0xFFFFF)..];
                return DmaHighWram[(int)(address & 0xFFFFF)..];
            default: return default;
        }
    }

    private ScuDmaMemory CreateScuDmaMemory(Peripherals peripherals) => new(
        (address, type) => GetScuDmaBuffer(peripherals, address, type),
        (address, size) =>
        {
            int offset = (int)(address & 0xFFFFF);
            uint count = size / 4;
            if ((address & 0x1E000000) == 0x06000000)
            {
                Span<byte> buffer = DmaHighWram[offset..];
                if (count > (uint)buffer.Length / 4) return false;
                peripherals.Cs2.RapidCopyT2(buffer, count);
                return true;
            }
            if ((address & 0x1FF00000) == 0x00200000)
            {
                Span<byte> buffer = DmaLowWram[offset..];
                if (count > (uint)buffer.Length / 4) return false;
                peripherals.Cs2.RapidCopyT2(buffer, count);
                return true;
            }
            return false;
        },
        (address, length) => peripherals.SoundChip!.NotifyDmaSoundRamWrite(address, length));
}
