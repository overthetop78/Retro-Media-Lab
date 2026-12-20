using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn;

namespace RetroMediaLab.LocalEmulationTests.Emulation.Sega.SegaEmu;

public sealed class SaturnSoundCpuTests
{
    [Fact]
    public void SoundCpuSeesTimerIrqOnlyAfterItsSampleBoundary()
    {
        var host = new SaturnScspHost(
            new(static () => 0, static () => 0, static (_, _, _) => { }, static _ => { }),
            new(static () => { }, static () => 0), ScspEngine.Scsp2);
        Scsp chip = host.Chip;
        try
        {
            chip.SoundRamWriteWord(0, 2);
            chip.SoundRamWriteWord(2, 0);
            chip.SoundRamWriteWord(4, 0);
            chip.SoundRamWriteWord(6, 0x100);
            chip.SoundRamWriteWord(0x68, 0);
            chip.SoundRamWriteWord(0x6A, 0x200);
            ushort[] wait = [0x4E72, 0x2000, 0x60FE];
            ushort[] handler = [0x13FC, 0x005A, 0, 0x1000, 0x4E73];
            for (int i = 0; i < wait.Length; i++) chip.SoundRamWriteWord((uint)(0x100 + i * 2), wait[i]);
            for (int i = 0; i < handler.Length; i++) chip.SoundRamWriteWord((uint)(0x200 + i * 2), handler[i]);
            chip.WriteWord(0x426, 0x40);
            chip.WriteWord(0x418, 0x00FE);
            chip.WriteWord(0x41E, 0x40);
            host.StartSoundCpu();
            Func<uint, uint> run = host.ExecuteSoundCycles;
            run(511);
            Assert.Equal(0, chip.SoundRamReadByte(0x1000));
            Assert.Equal(0, chip.ReadWord(0x420) & 0x40);
            run(1);
            Assert.Equal(0x40, chip.ReadWord(0x420) & 0x40);
            Assert.Equal(0, chip.SoundRamReadByte(0x1000));
            run(256);
            Assert.Equal(0x5A, chip.SoundRamReadByte(0x1000));
        }
        finally { host.Dispose(); }
    }
}
