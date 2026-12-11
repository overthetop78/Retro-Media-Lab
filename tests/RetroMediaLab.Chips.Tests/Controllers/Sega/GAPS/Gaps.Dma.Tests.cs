using RetroMediaLab.Chips.Controllers.Sega.GAPS;
using System.IO;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega;

public sealed class GapsDmaTests
{
    [Fact]
    public void ResetClearsOffsetAndInterruptButPreservesDmaRam()
    {
        bool interrupt = false;
        var chip = new Gaps(() => { }, value => interrupt = value);
        chip.WriteMem(0x142c, 123, 4);
        chip.WriteMem(0x1414, 1, 4);
        chip.SetPciIrq(1);
        chip.WriteMem(0x840000, 0x12345678, 4);
        Assert.True(interrupt);
        chip.Reset();
        Assert.False(interrupt);
        Assert.Equal(0u, chip.ReadMem(0x142c, 4));
        Assert.Equal(0x12345678u, chip.ReadMem(0x848000, 4));
        chip.WriteMem(0x1414, 1, 4);
        Assert.False(interrupt);
        chip.SetPciIrq(1);
        Assert.True(interrupt);
    }

    [Fact]
    public void CpuWidthsBoundariesDetachedDeviceAndRestoredInterrupt()
    {
        bool interrupt = false;
        var chip = new Gaps(() => { }, value => interrupt = value);
        chip.Reset();
        foreach (uint size in new uint[] { 1, 2, 4 })
        foreach (uint offset in new uint[] { 0, 32764, 32767 })
        {
            uint mask = size == 1 ? 0xffu : size == 2 ? 0xffffu : uint.MaxValue;
            chip.WriteMem(0x840000 + offset, 0x12345678, size);
            Assert.Equal(0x12345678u & mask, chip.ReadMem(0x840000 + offset, size));
            chip.WriteMem(0x1500, 0x89abcdef, size);
            Assert.Equal(0x89abcdefu & mask, chip.ReadMem(0x1500, size));
            Assert.Equal(mask, chip.ReadMem(0x1600, size));
            Assert.Equal(mask, chip.ReadMem(0x1700, size));
        }
        Assert.Equal(0xffffu, chip.ReadMem(0x15ff, 2));
        chip.WriteMem(0x15ff, 0x12345678, 4);
        Assert.Throws<ArgumentOutOfRangeException>(() => chip.ReadMem(0x840000, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => chip.WriteMem(0x840000, 0, 3));
        chip.WriteMem(0x1414, 1, 4);
        chip.SetPciIrq(1);
        Assert.True(interrupt);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true);
        chip.Serialize(writer);
        writer.Flush();
        byte[] context = stream.ToArray();
        chip.SetPciIrq(0);
        Assert.False(interrupt);
        stream.Position = 0;
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true);
        chip.Deserialize(reader);
        Assert.True(interrupt);
        using var restored = new MemoryStream();
        using var restoredWriter = new BinaryWriter(restored);
        chip.Serialize(restoredWriter);
        restoredWriter.Flush();
        Assert.Equal(context, restored.ToArray());
        Assert.Equal(0x200 + 32768 + 5, context.Length);
        Array.Fill(context, (byte)0xff, context.Length - 5, 4);
        using var unmasked = new MemoryStream(context);
        using var unmaskedReader = new BinaryReader(unmasked);
        chip.Deserialize(unmaskedReader);
        using var masked = new MemoryStream();
        using var maskedWriter = new BinaryWriter(masked);
        chip.Serialize(maskedWriter);
        maskedWriter.Flush();
        Assert.Equal(32767u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(masked.ToArray().AsSpan(context.Length - 5)));
    }

    public static IEnumerable<object[]> Boundaries()
    {
        foreach(ulong address in new ulong[]{0,32760,32767,ulong.MaxValue})
            foreach(int length in new[]{0,1,2,4,96,1514,32768,65540})
                yield return new object[]{address,length};
    }

    [Theory]
    [MemberData(nameof(Boundaries))]
    public void ReadDmaPreservesCircularByteOrder(ulong address,int length)
    {
        var chip=new Gaps(()=>{},_=>{});
        byte[] ram=Enumerable.Range(0,32768).Select(i=>(byte)(i*13+(i>>8))).ToArray();chip.WriteDma(0,ram);
        byte[] received=new byte[length];chip.ReadDma(address,received);
        for(int i=0;i<length;i++)Assert.Equal(ram[(int)(unchecked(address+(ulong)i)&32767)],received[i]);
    }

    [Theory]
    [MemberData(nameof(Boundaries))]
    public void WriteDmaPreservesCircularByteOrder(ulong address,int length)
    {
        var chip=new Gaps(()=>{},_=>{});
        byte[] source=Enumerable.Range(0,length).Select(i=>(byte)(i*13+(i>>8))).ToArray();
        byte[] expected=new byte[32768];
        for(int i=0;i<length;i++)expected[(int)(unchecked(address+(ulong)i)&32767)]=source[i];
        chip.WriteDma(address,source);byte[] actual=new byte[32768];chip.ReadDma(0,actual);Assert.Equal(expected,actual);
    }

    [Fact]
    public void CpuMemoryAndDmaShareWrappingAndOffset()
    {
        var chip=new Gaps(()=>{},_=>{});chip.Reset();
        chip.WriteMem(0x847fff,0x12345678,4);byte[] bytes=new byte[4];chip.ReadDma(32767,bytes);
        Assert.Equal(new byte[]{0x78,0x56,0x34,0x12},bytes);Assert.Equal(0x12345678u,chip.ReadMem(0x847fff,4));
        chip.WriteMem(0x142c,32765,4);chip.WriteMem(0x848002,0x90abcdef,4);
        Assert.Equal(0x90abcdefu,chip.ReadMem(0x847fff,4));Assert.Equal(0x90abcdefu,chip.ReadMem(0x848002,4));
    }
}
