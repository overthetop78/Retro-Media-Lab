using System.Buffers.Binary;
using System.Text.Json;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3000.Services;

namespace RetroMediaLab.Tests.Emulation;

public sealed class A3000ClockTests
{
    [Theory]
    [InlineData(7_000_000, 8_000_000)]
    [InlineData(8_000_000, 8_000_000)]
    [InlineData(12_000_000, 8_000_000)]
    [InlineData(32_000_000, 8_000_000)]
    [InlineData(7_000_000, 6_000_000)]
    [InlineData(8_000_000, 1_000_000)]
    public void IntegralAndFractionalClocksResumeFromAnIntermediatePhase(int clock, int memoryClock)
    {
        byte[] rom = new byte[65536];
        BinaryPrimitives.WriteUInt32LittleEndian(rom, 0xeafffffe);
        using var machine = new A3000Machine(rom, 1024 * 1024, clock, memoryClock,
            initialTime: new DateTime(1993, 1, 1), serialPort: false);
        long start = machine.MasterTicks;
        using var initial = JsonDocument.Parse(machine.CaptureNativeContext());
        long phase = initial.RootElement.GetProperty("CpuPhase").GetInt64();
        for (int i = 0; i < 103; i++) machine.InternalCycle();
        Assert.Equal((phase + 103L * 24_000_000) / clock, machine.MasterTicks - start);
        byte[] snapshot = machine.CaptureNativeContext();
        for (int i = 0; i < 1000; i++) machine.InternalCycle();
        byte[] expected = machine.CaptureNativeContext();
        machine.LoadNativeContext(snapshot);
        for (int i = 0; i < 1000; i++) machine.InternalCycle();
        Assert.Equal(expected, machine.CaptureNativeContext());
    }
}
