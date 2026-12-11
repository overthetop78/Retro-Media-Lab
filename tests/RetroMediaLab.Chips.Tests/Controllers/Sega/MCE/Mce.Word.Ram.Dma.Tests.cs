using RetroMediaLab.Chips.Controllers.Sega.MCE;
using RetroMediaLab.Chips.Tests.Shared.Controllers;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega;

public sealed class MceWordRamDmaTests
{
    [Fact]
    public void DotWritesMaskEveryByteForBothBanksAndAllPriorities()
    {
        var bus = new MegaCdChipBus();
        var chip = new MceGraphics(bus);
        chip.Initialize();
        for (int priority = 0; priority < 4; priority++)
        for (int bank = 0; bank < 2; bank++)
        foreach (byte previous in new byte[] { 0, 0x0f, 0xf0, 0xff, 0x12, 0xa7 })
        for (uint value = 0; value < 256; value++)
        {
            bus.Registers[1].Word = (ushort)(priority << 3);
            for (uint parity = 0; parity < 2; parity++)
            {
                bus.WordRam[bank].Span[1] = previous;
                if (bank == 0) chip.WriteDot0Byte(parity, value);
                else chip.WriteDot1Byte(parity, value);
                int incoming = parity == 0 ? (previous & 15) | ((int)(value & 15) << 4) : (previous & 240) | (int)(value & 15);
                Assert.Equal(Priority(previous, incoming, priority), bus.WordRam[bank].Span[1]);
            }
            bus.WordRam[bank].Span[1] = previous;
            if (bank == 0) chip.WriteDot0Word(0, value * 0x101);
            else chip.WriteDot1Word(0, value * 0x101);
            Assert.Equal(Priority(previous, (int)((value & 15) * 17), priority), bus.WordRam[bank].Span[1]);
        }

        static byte Priority(int previous, int incoming, int mode)
        {
            int low = mode switch { 0 => incoming & 15, 1 => (previous & 15) != 0 ? previous & 15 : incoming & 15, 2 => (incoming & 15) != 0 ? incoming & 15 : previous & 15, _ => previous & 15 };
            int high = mode switch { 0 => incoming & 240, 1 => (previous & 240) != 0 ? previous & 240 : incoming & 240, 2 => (incoming & 240) != 0 ? incoming & 240 : previous & 240, _ => previous & 240 };
            return (byte)(high | low);
        }
    }

    [Fact]
    public void ThreeRoutesMatchPerWordOracleIncludingWrapAndOddLengths()
    {
        foreach (int bank in new[] { 0, 1, 2 })
        foreach (var sample in new (ushort source, ushort destination, uint length)[]
        {
            (0, 0, 0), (1, 0xffff, 1), (0x3ffe, 0x3fff, 2049),
            (0xffff, 0x7fff, 0x40010), (28, 16, 2048)
        })
        {
            var bus = new MegaCdChipBus();
            for (int i = 0; i < bus.CdcBytes.Length; i++)
                bus.CdcBytes[i] = (byte)(i * 13 + (i >> 8));
            var chip = new MceGraphics(bus);
            int capacity = bank == 2 ? 0x40000 : 0x20000;
            byte[] expected = new byte[capacity];
            int source = sample.source & 0x3ffe;
            int target = (sample.destination << 3) & (capacity - 2);
            for (uint word = 0; word < sample.length / 2; word++)
            {
                ushort value = (ushort)((bus.CdcBytes[source] << 8) | bus.CdcBytes[source + 1]);
                BitConverter.TryWriteBytes(expected.AsSpan(target, 2), value);
                source = (source + 2) & 0x3fff;
                target = (target + 2) & (capacity - 1);
            }
            bus.CdcDataAddress.Word = sample.source;
            bus.Registers[5].Word = sample.destination;
            if (bank == 0) chip.DmaWordRam0(sample.length);
            else if (bank == 1) chip.DmaWordRam1(sample.length);
            else chip.DmaWordRam2M(sample.length);
            byte[] actual = bank == 2 ? bus.WordRam2M : bus.WordRam[bank].ToArray();
            Assert.Equal(expected, actual);
            Assert.Equal(unchecked((ushort)(sample.source + (sample.length & ~1u))), bus.CdcDataAddress.Word);
            Assert.Equal(unchecked((ushort)(sample.destination + ((sample.length >> 1) >> 2))), bus.Registers[5].Word);
        }
    }

    [Fact]
    public void BankRemappingUsesCurrentSharedWindow()
    {
        var bus = new MegaCdChipBus();
        var chip = new MceGraphics(bus);
        Memory<byte> original = bus.WordRam[0];
        byte[] backing = new byte[0x20020];
        bus.WordRam[0] = backing.AsMemory(16, 0x20000);
        bus.CdcBytes[0] = 0x12;
        bus.CdcBytes[1] = 0x34;
        chip.DmaWordRam0(2);
        Assert.Equal(BitConverter.GetBytes((ushort)0x1234), backing.AsSpan(16, 2).ToArray());
        Assert.All(original.ToArray(), value => Assert.Equal(0, value));
        Assert.All(backing.AsSpan(0, 16).ToArray(), value => Assert.Equal(0, value));
        chip.Cycles = 123456;
        byte[] context = new byte[MceGraphics.ContextSize];
        Assert.Equal(28, chip.SaveContext(context));
        chip.Cycles = 0;
        Assert.Equal(28, chip.LoadContext(context));
        Assert.Equal(123456u, chip.Cycles);
        byte[] restored = new byte[context.Length];
        chip.SaveContext(restored);
        Assert.Equal(context, restored);
    }
}
