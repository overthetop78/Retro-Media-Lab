using RetroMediaLab.Chips.Controllers.Sega.GAPS;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega;

public sealed class GapsDmaTests
{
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
