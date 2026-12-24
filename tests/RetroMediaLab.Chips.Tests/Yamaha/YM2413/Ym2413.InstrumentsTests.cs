using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    internal static readonly (byte Register,byte Value)[] Commands = [
        (0,0x71),(1,0x61),(2,0x1e),(3,0x17),(4,0xf0),(5,0x78),(6,0),(7,0x17),
        (0x30,0x10),(0x31,0x20),(0x32,0x30),(0x33,0x40),(0x34,0x50),(0x35,0x60),
        (0x36,0x70),(0x37,0x80),(0x38,0x90),
        (0x10,0x80),(0x11,0x90),(0x12,0xa0),(0x13,0xb0),(0x14,0xc0),(0x15,0xd0),(0x16,0xe0),(0x17,0xf0),(0x18,0x88),
        (0x20,0x15),(0x21,0x17),(0x22,0x19),(0x23,0x15),(0x24,0x17),(0x25,0x19),(0x26,0x15),(0x27,0x17),(0x28,0x19),(0x0e,0x3f)];
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(14)]
    [InlineData(15)]
    public void InstrumentsLfoEnvelopesAndRestorePreservePcm(int instrument)
    {
        var chip=new Chip.Sample();Configure(chip);chip.Write(0,0x0e);chip.Write(1,0);
        chip.Write(0,0x30);chip.Write(1,(uint)(instrument<<4));
        int[] warm=new int[8192];chip.Update(warm,4096);Assert.Contains(warm,v=>v!=0);
        // Save with an address awaiting its data write, preserving the register latch too.
        chip.Write(0,0x20);byte[] saved=new byte[Chip.Sample.ContextSize];chip.SaveContext(saved);
        for(int repeat=0;repeat<3;repeat++)
        {
            chip.Write(1,5);int[] expected=new int[2048];chip.Update(expected,1024);
            chip.LoadContext(saved);chip.Write(1,5);int[] actual=new int[2048];chip.Update(actual,1024);
            Assert.Equal(expected,actual);chip.LoadContext(saved);
        }
        Assert.Throws<ArgumentException>(()=>chip.LoadContext(new byte[Chip.Sample.ContextSize-1]));
    }
}

public sealed partial class Ym2413CycleTests
{
    [Fact]
    public void SharedInstrumentRomPreservesOriginalCyclePatches()
    {
        var patches=(Array)typeof(Chip.Cycle).GetField("Ym2413InstrumentPatches",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.GetValue(null)!;
        var bytes=new List<byte>();
        foreach(object patch in patches)
            foreach(string name in new[]{"tl","dc","dm","fb","am","vib","et","ksr","multi","ksl","ar","dr","sl","rr"})
            {
                object value=patch.GetType().GetField(name)!.GetValue(patch)!;
                if(value is byte[] data)bytes.AddRange(data);else bytes.Add((byte)value);
            }
        Assert.Equal("1A0D3ECDF271EEEA6C8A74C6DDBD48C1970F43F4244AA84381844764D478F162",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes.ToArray())));
    }
}

