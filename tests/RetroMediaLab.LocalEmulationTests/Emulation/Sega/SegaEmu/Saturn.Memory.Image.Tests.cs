using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

namespace RetroMediaLab.Tests.Emulation.Sega.SegaEmu;
public sealed class SaturnMemoryImageTests
{
    [Theory]
    [InlineData(1, 8, 5)]
    [InlineData(2, 8, 5)]
    [InlineData(3, 8, 5)]
    [InlineData(1, 7, 7)]
    [InlineData(2, 8, 8)]
    [InlineData(3, 7, 7)]
    public void PartialLoadAndSavePreserveEveryByte(int type, int capacity, int count)
    {
        byte[] source = Enumerable.Range(1, count).Select(i => (byte)i).ToArray();
        byte[] memory = Enumerable.Repeat((byte)0xCC, capacity).ToArray();
        using var input = new MemoryStream(source);
        Assert.True(SaturnMemoryImage.Load(memory, (SaturnMemoryImageLayout)(type), input));
        for (int i = 0; i < capacity; i++)
        {
            int physical = type switch
            {
                2 when BitConverter.IsLittleEndian => i ^ 1,
                3 when BitConverter.IsLittleEndian => capacity - i - 1,
                _ => i
            };
            Assert.Equal(i < count ? source[i] : (byte)0xCC, memory[physical]);
        }

        using var output = new MemoryStream();
        Assert.True(SaturnMemoryImage.Save(memory, (SaturnMemoryImageLayout)(type), output));
        Assert.Equal(source, output.ToArray()[..count]);
        Assert.All(output.ToArray()[count..], b => Assert.Equal(0xCC, b));
    }

    [Fact]
    public void OddWordSwappedBufferAndReadFailureDoNotMutateMemory()
    {
        byte[] memory = [1, 2, 3];
        byte[] original = memory.ToArray();
        using var odd = new MemoryStream(new byte[3]);
        Assert.Equal(!BitConverter.IsLittleEndian, SaturnMemoryImage.Load(memory, (SaturnMemoryImageLayout)(2), odd));
        if (BitConverter.IsLittleEndian)
            Assert.Equal(original, memory);
        using var output = new MemoryStream();
        Assert.Equal(!BitConverter.IsLittleEndian, SaturnMemoryImage.Save(memory, (SaturnMemoryImageLayout)(2), output));
        if (BitConverter.IsLittleEndian)
            Assert.Equal(0, output.Length);
        foreach (int type in new[]
        {
            1,
            2,
            3
        }

        )
        {
            byte[] target = [1, 2, 3, 4];
            using var broken = new BrokenStream();
            Assert.False(SaturnMemoryImage.Load(target, (SaturnMemoryImageLayout)(type), broken));
            Assert.Equal(new byte[] { 1, 2, 3, 4 }, target);
        }
    }

    private sealed class BrokenStream : MemoryStream
    {
        public BrokenStream() : base(new byte[4])
        {
        }

        public override int Read(Span<byte> buffer)
        {
            buffer[0] = 99;
            throw new IOException("expected");
        }
    }
}
