using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

public sealed partial class Ym2413Tests
{
    internal static void Configure(Chip.Sample chip)
    {
        chip.Reset();
        foreach(var c in Commands){chip.Write(0,c.Register);chip.Write(1,c.Value);}
    }
    private static object StateOf(Chip.Sample chip) => typeof(Chip.Sample).GetField("_state",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(chip)!;
    private static T Field<T>(object state,string name) => (T)state.GetType().GetField(name)!.GetValue(state)!;
    private static object Operator(Chip.Sample chip,int channel,int slot) => Field<Array>(Field<Array>(StateOf(chip),"Channels").GetValue(channel)!,"Operators").GetValue(slot)!;
    private static void Register(Chip.Sample chip,uint address,uint value) {chip.Write(0,address);chip.Write(1,value);}
    [Fact]
    public void SustainChangeRefreshesReleaseRatesWithoutChangingPitch()
    {
        var chip = new Chip.Sample();
        chip.Reset();
        Register(chip, 0x00, 0x00);
        Register(chip, 0x01, 0x00);
        Register(chip, 0x10, 0x80);
        Register(chip, 0x20, 0x04);
        // Key scale is 4 >> 2 = 1: release table indices 45 and 37 give shifts 6 and 8.
        uint[] frequencies = new uint[2];
        for (int slot = 0; slot < 2; slot++)
        {
            frequencies[slot] = Field<uint>(Operator(chip, 0, slot), "freq");
            Assert.Equal((byte)6, Field<byte>(Operator(chip, 0, slot), "eg_sh_rs"));
        }

        Register(chip, 0x20, 0x24);
        for (int slot = 0; slot < 2; slot++)
        {
            Assert.Equal((byte)8, Field<byte>(Operator(chip, 0, slot), "eg_sh_rs"));
            Assert.Equal(frequencies[slot], Field<uint>(Operator(chip, 0, slot), "freq"));
        }
        Register(chip, 0x20, 0x04);
        for (int slot = 0; slot < 2; slot++)
        {
            Assert.Equal((byte)6, Field<byte>(Operator(chip, 0, slot), "eg_sh_rs"));
            Assert.Equal(frequencies[slot], Field<uint>(Operator(chip, 0, slot), "freq"));
        }
    }
    [Fact]
    public void AddressLatchAcceptsSuccessiveDataWithoutMachineStatus()
    {
        var chip=new Chip.Sample();chip.Reset();chip.Write(2,0x30);chip.Write(1,0x34);chip.Write(1,0x56);
        Assert.Equal((byte)0x56,Field<byte[]>(StateOf(chip),"instvol_r")[0]);
        byte[] context=new byte[Chip.Sample.ContextSize];chip.SaveContext(context);Assert.Equal((byte)0x30,context[5964]);
        Assert.Null(typeof(Chip.Sample).GetMethod("Read"));
    }
}

public sealed partial class Ym2413CycleTests
{
    private static void Configure(Chip.Cycle chip)
    {
        chip.Reset(Chip.Cycle.Ym2413);Span<int> output=stackalloc int[2];
        foreach(var c in Ym2413Tests.Commands)
        {
            chip.Write(0,c.Register);for(int i=0;i<3;i++)Clock(chip,output);
            chip.Write(1,c.Value);for(int i=0;i<51;i++)Clock(chip,output);
        }
    }
}

