using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using System.Reflection;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH1;
public sealed class Sh7034PeripheralsTests
{
    private sealed class Trace
    {
        public int Requests, Writes, Interrupts;
        public bool Request;
        public Action? OnInterrupt;
        public Action? OnRequest;
        public List<(int Vector, int Priority)> InterruptTrace = [];
        public List<(uint Address, int Width)> ReadTrace = [], WriteTrace = [];
    }

    private readonly struct Bus(Trace trace) : ISh2Bus
    {
        public byte Read8(uint a) { trace.ReadTrace.Add((a, 1)); return 0xA5; }
        public ushort Read16(uint a) { trace.ReadTrace.Add((a, 2)); return 0xA5B6; }
        public uint Read32(uint a) => 0xA5B6C7D8;
        public void Write8(uint a, byte v) { trace.Writes++; trace.WriteTrace.Add((a, 1)); }
        public void Write16(uint a, ushort v) { trace.Writes++; trace.WriteTrace.Add((a, 2)); }
        public void Write32(uint a, uint v) => trace.Writes++;
    }

    private sealed class Serial : ISerialDevice
    {
        public int Reads, Writes;
        public Action? OnBit;
        public int GetSerialBit()
        {
            Reads++;
            return Reads & 1;
        }

        public void SetSerialBit(int bit)
        {
            Writes++;
            OnBit?.Invoke();
        }
    }

    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static T Field<T>(Sh7034Peripherals<Bus> chip, string name) => (T)chip.GetType().GetField(name, Flags)!.GetValue(chip)!;
    private static Sh7034Peripherals<Bus> Create(Trace trace)
    {
        Sh7034Peripherals<Bus> chip = new(new(trace), () =>
        {
            trace.Requests++;
            trace.OnRequest?.Invoke();
            return trace.Request;
        }, () =>
        {
        }, (vector, priority) =>
        {
            trace.Interrupts++;
            trace.InterruptTrace.Add((vector, priority));
            trace.OnInterrupt?.Invoke();
        });
        chip.Initialize();
        return chip;
    }

    [Fact]
    public void SerialPreservesBitBoundaryAndUsesNewBrrAfterCallback()
    {
        Trace trace = new();
        var chip = Create(trace);
        var serial = new Serial();
        chip.Write8(0x05FFFEC1, 10);
        chip.Write8(0x05FFFEC2, 0x30);
        chip.Write8(0x05FFFEC3, 0x96);
        chip.Write8(0x05FFFEC4, 0);
        serial.OnBit = () => chip.Write8(0x05FFFEC1, 0);
        chip.RunOnchipCycles(44, serial);
        Assert.Equal(0, serial.Reads);
        chip.RunOnchipCycles(1, serial);
        Assert.Equal(1, serial.Reads);
        // The queued byte remains active; the BRR update applies to the next bit.
        chip.RunOnchipCycles(4, serial);
        Assert.Equal(1, serial.Reads);
        chip.RunOnchipCycles(1, serial);
        Assert.Equal(2, serial.Reads);
        chip.RunOnchipCycles(1024, serial);
        Assert.Equal(8, serial.Reads);
        Assert.Equal(0, Field<Sh7034State.SerialChannel[]>(chip, "_sci")[0].SerialClockCounter);
    }

    [Fact]
    public void SerialResetInsideCallbackDoesNotRevivePendingByte()
    {
        var chip = Create(new());
        var serial = new Serial();
        chip.Write8(0x05FFFEC1, 0);
        chip.Write8(0x05FFFEC2, 0x30);
        chip.Write8(0x05FFFEC3, 0x96);
        chip.Write8(0x05FFFEC4, 0);
        serial.OnBit = chip.Initialize;
        chip.RunOnchipCycles(1000, serial);
        Assert.Equal(1, serial.Reads);
        Assert.Equal(1, serial.Writes);
        Assert.Equal(0, Field<Sh7034State.SerialChannel[]>(chip, "_sci")[0].SerialClockCounter);
    }

    [Fact]
    public void ReceiveInterruptCanResetThePeripheralDuringABatchedCall()
    {
        Trace trace = new();
        var chip = Create(trace);
        var serial = new Serial();
        trace.OnInterrupt = chip.Initialize;
        chip.Write8(0x05FFFEC1, 0);
        chip.Write8(0x05FFFEC2, 0x70);
        chip.Write8(0x05FFFEC3, 0x96);
        chip.Write8(0x05FFFEC4, 0);
        chip.Write8(0x05FFFEC3, 0x69);
        Assert.Equal(0, chip.Read8(0x05FFFEC4) & 4);
        chip.RunOnchipCycles(1024, serial);
        Assert.Equal(1, trace.Interrupts);
        Assert.Equal(8, serial.Reads);
        Assert.Equal(8, serial.Writes);
        var state = Field<Sh7034State.SerialChannel[]>(chip, "_sci")[0];
        Assert.Equal(0, state.SerialClockCounter);
        Assert.Equal(0, state.TsrCounter);
        Assert.Equal(0, state.RsrCounter);
    }

    [Fact]
    public void DmaPollsEveryActiveCycleAndStopsAfterCompletion()
    {
        Trace trace = new();
        var chip = Create(trace);
        chip.ExecuteDma(1000);
        Assert.Equal(0, trace.Requests);
        var channels = Field<Sh7034State.DmaChannel[]>(chip, "_dmac");
        channels[1] = new()
        {
            Sar = 0x09000000,
            Dar = 0x09001000,
            Tcr = 3,
            Chcr = 0x520D,
            IsActive = true
        };
        chip.GetType().GetField("_dmaor", Flags)!.SetValue(chip, (ushort)1);
        chip.ExecuteDma(8);
        Assert.Equal(8, trace.Requests);
        Assert.Equal(0, trace.Writes);
        trace.Request = true;
        chip.ExecuteDma(1000);
        Assert.Equal(11, trace.Requests);
        Assert.Equal(3, trace.Writes);
        Assert.Equal(1, trace.Interrupts);
        Assert.Equal(0, channels[1].Tcr);
        Assert.Equal(0x09000006u, channels[1].Sar);
        Assert.Equal(0x09001006u, channels[1].Dar);
        Assert.Equal(2, channels[1].Chcr & 2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void StoppedTimerAndNonPositiveBudgetsPreserveCounterAndFlags(int channel)
    {
        Trace trace = new();
        var chip = Create(trace);
        var itu = Field<Sh7034State>(chip, "_itu");
        ref var timer = ref itu.Channels[channel];
        timer.Tcnt = 0x1234;
        timer.TcntFraction = 3;
        timer.Gra = 0;
        timer.Grb = 0xFFFF;
        timer.Tier = 7;
        timer.Tsr = 0x80;
        itu.Tstr = 0;
        chip.TickTimerFast(channel, 1024);
        itu.Tstr = (byte)(1 << channel);
        chip.TickTimerFast(channel, 0);
        chip.TickTimerFast(channel, -1);
        Assert.Equal(0x1234, timer.Tcnt);
        Assert.Equal(3, timer.TcntFraction);
        Assert.Equal(0x80, timer.Tsr);
        Assert.Empty(trace.InterruptTrace);
    }

    [Theory]
    [InlineData(0, 12)]
    [InlineData(1, 13)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 3)]
    public void TimerCompareOccursWhenLeavingMatchingCountAndUsesItsOwnVector(int channel, int priority)
    {
        Trace trace = new();
        var chip = Create(trace);
        var intc = new Sh7034State.InterruptController { Iprc = 0xABCD, Iprd = 0x1234 };
        chip.GetType().GetField("_intc", Flags)!.SetValue(chip, intc);
        var itu = Field<Sh7034State>(chip, "_itu");
        itu.Tstr = (byte)(1 << channel);
        ref var timer = ref itu.Channels[channel];
        timer.Tcr = timer.Tior = 0;
        timer.Tcnt = 100;
        timer.Gra = 101;
        timer.Grb = 103;
        timer.Tier = 7;
        timer.Tsr = 0;
        chip.TickTimerFast(channel, 1);
        Assert.Empty(trace.InterruptTrace);
        chip.TickTimerFast(channel, 1);
        Assert.Equal((80 + channel * 4, priority), Assert.Single(trace.InterruptTrace));
        trace.InterruptTrace.Clear();
        chip.TickTimerFast(channel, 1);
        Assert.Empty(trace.InterruptTrace);
        chip.TickTimerFast(channel, 1);
        Assert.Equal((81 + channel * 4, priority), Assert.Single(trace.InterruptTrace));
        trace.InterruptTrace.Clear();
        timer.Tcnt = 0xFFFF;
        timer.Gra = timer.Grb = 0xFFFE;
        chip.TickTimerFast(channel, 1);
        Assert.Equal(0, timer.Tcnt);
        Assert.Equal(4, timer.Tsr & 4);
        Assert.Equal((82 + channel * 4, priority), Assert.Single(trace.InterruptTrace));
    }

    [Fact]
    public void DmaByteAndWordAddressModesAndAllInterruptVectorsFollowTheManual()
    {
        for (int channel = 0; channel < 4; channel++)
        foreach (int width in new[] { 1, 2 })
        for (int sourceMode = 0; sourceMode < 3; sourceMode++)
        for (int destinationMode = 0; destinationMode < 3; destinationMode++)
        {
            Trace trace = new() { Request = true };
            var chip = Create(trace);
            chip.GetType().GetField("_dmaor", Flags)!.SetValue(chip, (ushort)1);
            chip.GetType().GetField("_intc", Flags)!.SetValue(chip, new Sh7034State.InterruptController { Iprc = 0xAB00 });
            var channels = Field<Sh7034State.DmaChannel[]>(chip, "_dmac");
            channels[channel] = new() { Sar = 0x09002000, Dar = 0x09003000, Tcr = 3, IsActive = true,
                Chcr = (ushort)(0x205 | (width == 2 ? 8 : 0) | (sourceMode << 12) | (destinationMode << 14)) };
            for (int i = 0; i < 3; i++) chip.AssertDreq(channel);
            int sourceStep = sourceMode == 1 ? width : sourceMode == 2 ? -width : 0;
            int destinationStep = destinationMode == 1 ? width : destinationMode == 2 ? -width : 0;
            Assert.Equal(Enumerable.Range(0, 3).Select(i => ((uint)(0x09002000 + sourceStep * i), width)), trace.ReadTrace);
            Assert.Equal(Enumerable.Range(0, 3).Select(i => ((uint)(0x09003000 + destinationStep * i), width)), trace.WriteTrace);
            Assert.Equal((uint)(0x09002000 + sourceStep * 3), channels[channel].Sar);
            Assert.Equal((uint)(0x09003000 + destinationStep * 3), channels[channel].Dar);
            Assert.Equal(0, channels[channel].Tcr);
            Assert.Equal(2, channels[channel].Chcr & 2);
            Assert.Equal((72 + channel * 2, channel < 2 ? 10 : 11), Assert.Single(trace.InterruptTrace));
        }
    }

    [Fact]
    public void DmaReadsControlAgainAfterTheRequestCallback()
    {
        Trace trace = new() { Request = true };
        var chip = Create(trace);
        var channels = Field<Sh7034State.DmaChannel[]>(chip, "_dmac");
        channels[1] = new() { Sar = 0x09002000, Dar = 0x09003000, Tcr = 2, IsActive = true, Chcr = 0x520D };
        chip.GetType().GetField("_dmaor", Flags)!.SetValue(chip, (ushort)1);
        trace.OnRequest = () => channels[1].Chcr = 0x5205;
        chip.ExecuteDma(1);
        Assert.Equal((0x09002000u, 1), Assert.Single(trace.ReadTrace));
        Assert.Equal(0x09002001u, channels[1].Sar);
        Assert.Equal(0x09003001u, channels[1].Dar);
    }

    [Fact]
    public void PrescalerOnlyTriggersACompareWhenTheCounterActuallyLeavesTheMatch()
    {
        foreach (byte clock in new byte[] { 1, 2, 3 })
        {
            Trace trace = new();
            var chip = Create(trace);
            var itu = Field<Sh7034State>(chip, "_itu");
            itu.Tstr = 1;
            ref var timer = ref itu.Channels[0];
            timer.Tcr = clock;
            timer.Tior = 0;
            timer.Tcnt = timer.Gra = 10;
            timer.Grb = 0xFFFF;
            timer.Tier = 1;
            timer.Tsr = timer.TcntFraction = 0;
            int divisor = 1 << clock;
            chip.TickTimerFast(0, divisor - 1);
            Assert.Empty(trace.InterruptTrace);
            Assert.Equal(10, timer.Tcnt);
            Assert.Equal(divisor - 1, timer.TcntFraction);
            chip.TickTimerFast(0, 1);
            Assert.Equal(11, timer.Tcnt);
            Assert.Equal((80, 0), Assert.Single(trace.InterruptTrace));
        }
    }
}
