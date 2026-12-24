using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    [Fact]
    public void NineChannelsHaveTwoOperatorsAndOneNativeTickPerSample()
    {
        var chip=new Chip.Sample();Configure(chip);
        object state=typeof(Chip.Sample).GetField("_state",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!.GetValue(chip)!;
        var channels=(Array)state.GetType().GetField("Channels")!.GetValue(state)!;
        Assert.Equal(9,channels.Length);
        foreach(object channel in channels)Assert.Equal(2,((Array)channel.GetType().GetField("Operators")!.GetValue(channel)!).Length);
        object firstChannel = channels.GetValue(0)!;
        for (uint block = 0; block < 8; block++)
        for (uint fnum = 0; fnum < 512; fnum++)
        {
            Register(chip, 0x10, fnum & 0xff);
            Register(chip, 0x20, (block << 1) | (fnum >> 8));
            uint expected = ((fnum << 1) << 12) >> (7 - (int)block);
            Assert.Equal(expected, Field<uint>(firstChannel, "fc"));
        }
        uint before=(uint)state.GetType().GetField("eg_cnt")!.GetValue(state)!;
        chip.Update(new int[2],1);
        Assert.Equal(before+1,(uint)state.GetType().GetField("eg_cnt")!.GetValue(state)!);
    }
}

public sealed partial class Ym2413CycleTests
{
    private static void Clock(Chip.Cycle chip, Span<int> output) => chip.Clock(output);
    private static int[] Render(Chip.Cycle chip,int count)
    {
        int[] output=new int[count*2];
        for(int i=0;i<count;i++)Clock(chip,output.AsSpan(i*2,2));
        return output;
    }
    [Fact]
    public void EighteenFourClockStagesAndSpacedWritesReachRegisters()
    {
        var chip=new Chip.Cycle();chip.Reset(Chip.Cycle.Ym2413);
        // 12 master clocks between address/data, then 84 before another write.
        chip.Write(0,0x30);Render(chip,3);chip.Write(1,0x52);Render(chip,21);
        var field=typeof(Chip.Cycle).GetField("_state",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!;
        object raw=field.GetValue(chip)!;object state=raw is Array array?array.GetValue(0)!:raw;
        uint before=(uint)state.GetType().GetField("cycles")!.GetValue(state)!;
        Render(chip,18);Assert.Equal(before,(uint)state.GetType().GetField("cycles")!.GetValue(state)!);
        var channels=(Array)state.GetType().GetField("inst")!.GetValue(state)!;
        Assert.Equal(9,channels.Length);Assert.Equal((byte)5,channels.GetValue(0));
        Assert.Equal((byte)2,((Array)state.GetType().GetField("vol")!.GetValue(state)!).GetValue(0));
    }
}

