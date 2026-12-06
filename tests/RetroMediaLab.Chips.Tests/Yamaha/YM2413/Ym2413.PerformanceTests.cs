using System.Reflection;
using Chip = RetroMediaLab.Chips.Audio.Yamaha.YM2413.Ym2413;

namespace RetroMediaLab.Chips.Tests.Yamaha.YM2413;

[Collection("YM2413")]
public sealed partial class Ym2413Tests
{

    [Fact]
    [Trait("Category", "Performance")]
    public void MeasuresSampleThroughputAndAllocations()
    {
        var chip=new Chip.Sample();chip.Reset();
        int[] buffer=new int[512];
        foreach(var command in Commands){chip.Write(0,command.Register);chip.Write(1,command.Value);chip.Update(buffer,3);}
        long warm=System.Diagnostics.Stopwatch.GetTimestamp();
        while(System.Diagnostics.Stopwatch.GetElapsedTime(warm).TotalSeconds<3.0)
            chip.Update(buffer,256);
        chip=new Chip.Sample();chip.Reset();
        foreach(var command in Commands){chip.Write(0,command.Register);chip.Write(1,command.Value);chip.Update(buffer,3);}
        for(int i=0;i<256;i++)chip.Update(buffer,256);
        for(int window=0;window<5;window++)
        {
            using var process=System.Diagnostics.Process.GetCurrentProcess();
            TimeSpan cpu=process.TotalProcessorTime;
            long allocated=GC.GetAllocatedBytesForCurrentThread(),start=System.Diagnostics.Stopwatch.GetTimestamp();
            for(int i=0;i<4096;i++)chip.Update(buffer,256);
            double seconds=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalSeconds;
            allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;
            ulong pcm=14695981039346656037;foreach(int value in buffer)pcm=unchecked((pcm^(uint)value)*1099511628211);
            Console.WriteLine($"YM_MEASURE engine=standard window={window} ns/unit={seconds*1e9/1048576:F3} units/s={1048576/seconds:F0} allocated={allocated} cpuMs={(process.TotalProcessorTime-cpu).TotalMilliseconds:F3} pcm={pcm:X16}");
        }
    }
    [Fact]
    [Trait("Category", "Performance")]
    public void MeasuresWarmConstructionCost()
    {
        for(int i=0;i<32;i++)GC.KeepAlive(new Chip.Sample());
        for(int window=0;window<5;window++)
        {
            using var process=System.Diagnostics.Process.GetCurrentProcess();
            TimeSpan cpu=process.TotalProcessorTime;
            long allocated=GC.GetAllocatedBytesForCurrentThread(),start=System.Diagnostics.Stopwatch.GetTimestamp();
            for(int i=0;i<64;i++)GC.KeepAlive(new Chip.Sample());
            double cost=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalNanoseconds/64;
            allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;
            Console.WriteLine($"YM_INIT window={window} ns/instance={cost:F3} allocated={allocated}");
        }
    }
}

[Collection("YM2413")]
public sealed partial class Ym2413CycleTests
{
    [Fact]
    [Trait("Category", "Performance")]
    public void MeasuresCycleThroughputAndAllocations()
    {
        var chip=new Chip.Cycle();chip.Reset(Chip.Cycle.Ym2413);int[] output=new int[2];
        foreach(var command in Ym2413Tests.Commands)
        {
            chip.Write(0,command.Register);for(int i=0;i<3;i++)Clock(chip,output);
            chip.Write(1,command.Value);for(int i=0;i<51;i++)Clock(chip,output);
        }
        long warm=System.Diagnostics.Stopwatch.GetTimestamp();
        while(System.Diagnostics.Stopwatch.GetElapsedTime(warm).TotalSeconds<3.0)
            for(int i=0;i<1024;i++)Clock(chip,output);
        chip=new Chip.Cycle();chip.Reset(Chip.Cycle.Ym2413);
        foreach(var command in Ym2413Tests.Commands)
        {
            chip.Write(0,command.Register);for(int i=0;i<3;i++)Clock(chip,output);
            chip.Write(1,command.Value);for(int i=0;i<51;i++)Clock(chip,output);
        }
        for(int i=0;i<65536;i++)Clock(chip,output);
        for(int window=0;window<5;window++)
        {
            using var process=System.Diagnostics.Process.GetCurrentProcess();
            TimeSpan cpu=process.TotalProcessorTime;
            long allocated=GC.GetAllocatedBytesForCurrentThread(),start=System.Diagnostics.Stopwatch.GetTimestamp();
            for(int i=0;i<1048576;i++)Clock(chip,output);
            double seconds=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalSeconds;
            allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;
            Console.WriteLine($"YM_MEASURE engine=cycle window={window} ns/unit={seconds*1e9/1048576:F3} units/s={1048576/seconds:F0} allocated={allocated} cpuMs={(process.TotalProcessorTime-cpu).TotalMilliseconds:F3} pcm={output[0]},{output[1]}");
        }
    }
}

