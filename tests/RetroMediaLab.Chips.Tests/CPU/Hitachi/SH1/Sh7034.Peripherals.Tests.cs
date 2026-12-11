using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using System.Reflection;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Services;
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
    }

    private readonly struct Bus(Trace trace) : ISh2Bus
    {
        public byte Read8(uint a) => 0xA5;
        public ushort Read16(uint a) => 0xA5B6;
        public uint Read32(uint a) => 0xA5B6C7D8;
        public void Write8(uint a, byte v) => trace.Writes++;
        public void Write16(uint a, ushort v) => trace.Writes++;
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
    private static T Field<T>(Sh7034<Bus> chip, string name) => (T)chip.GetType().GetField(name, Flags)!.GetValue(chip)!;
    private static Sh7034<Bus> Create(Trace trace)
    {
        Sh7034<Bus> chip = new(new(trace), () =>
        {
            trace.Requests++;
            return trace.Request;
        }, () =>
        {
        }, (_, _) =>
        {
            trace.Interrupts++;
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
}
