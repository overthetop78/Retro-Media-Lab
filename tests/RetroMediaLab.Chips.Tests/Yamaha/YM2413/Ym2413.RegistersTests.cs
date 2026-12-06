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
    private static object StateOf(Chip.Sample chip) => typeof(Chip.Sample).GetField("ym2413",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(chip)!;
    private static T Field<T>(object state,string name) => (T)state.GetType().GetField(name)!.GetValue(state)!;
    private static object Operator(Chip.Sample chip,int channel,int slot) => Field<Array>(Field<Array>(StateOf(chip),"P_CH").GetValue(channel)!,"SLOT").GetValue(slot)!;
    private static void Register(Chip.Sample chip,uint address,uint value) {chip.Write(0,address);chip.Write(1,value);}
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

