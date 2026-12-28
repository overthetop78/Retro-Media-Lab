using RetroMediaLab.Chips.IO.VLSI.VL86C410.Services;
using RetroMediaLab.Chips.Memory.VLSI.VL86C110.Services;
using RetroMediaLab.Chips.Video.VLSI.VL86C310.Enums;
using RetroMediaLab.Chips.Video.VLSI.VL86C310.Services;
using System.Buffers.Binary;
using RetroMediaLab.Chips.IO.Acorn.Archimedes.Keyboard.Services;
using static RetroMediaLab.Chips.Tests.Shared.Arm26TestCircuits;

namespace RetroMediaLab.Chips.Tests.IO.VLSI.VL86C410;
public sealed class IocTests
{
    [Theory]
    [InlineData(0, 31)]
    [InlineData(1, 31)]
    [InlineData(7, 31)]
    [InlineData(65535, 131073)]
    public void SingleTicksAndBatchesPreserveTimersAndBaudTransitions(int reload, int ticks)
    {
        Vl86C410 Timer()
        {
            var chip = new Vl86C410();
            chip.Reset(false);
            for (uint timer = 0; timer < 4; timer++)
            {
                uint address = 0x40 + timer * 0x10;
                chip.Write(address, (byte)reload);
                chip.Write(address + 4, (byte)(reload >> 8));
                chip.Write(address + 8, 0);
            }
            return chip;
        }
        var single = Timer(); var batch = Timer();
        int singleTransitions = 0, batchTransitions = 0;
        single.BaudTransitions = count => singleTransitions += count;
        batch.BaudTransitions = count => batchTransitions += count;
        try
        {
            for (int tick = 0; tick < ticks; tick++) single.Advance(1);
            batch.Advance(ticks);
            Assert.Equal(ticks / (reload + 1), singleTransitions);
            Assert.Equal(singleTransitions, batchTransitions);
            Assert.Equal(single.SaveContext(), batch.SaveContext());
        }
        finally { single.BaudTransitions = null; batch.BaudTransitions = null; }
    }

    [Fact]
    public void IocInterruptMasksAndClearRespectLatchedAndLevelInputs()
    {
        var ioc = new Vl86C410();
        ioc.Reset(cold: true);
        Assert.Equal(0x90, ioc.Read(0x10));
        Assert.False(ioc.Irq);
        ioc.Write(0x18, 0x10);
        Assert.True(ioc.Irq);
        ioc.Write(0x14, 0x10);
        Assert.False(ioc.Irq);
        ioc.SetIrqA(1, true);
        ioc.Write(0x14, 1);
        Assert.Equal(0x81, ioc.Read(0x10));
        ioc.Write(0x38, 0x80);
        Assert.True(ioc.Fiq);
        ioc.Write(0x38, 0);
        ioc.SetFlyback(true);
        ioc.Write(0x14, 8);
        ioc.SetFlyback(true);
        Assert.Equal(0, ioc.Read(0x10) & 8);
        ioc.SetFlyback(false);
        ioc.SetFlyback(true);
        Assert.Equal(8, ioc.Read(0x10) & 8);
    }

    [Fact]
    public void IocTimerOutputIsLatchedAndPeriodsDoNotDependOnCpuSpeed()
    {
        var ioc = new Vl86C410();
        ioc.Reset(cold: false);
        ioc.Write(0x40, 3);
        ioc.Write(0x44, 0);
        ioc.Write(0x48, 0);
        ioc.Advance(2);
        ioc.Write(0x4c, 0);
        Assert.Equal(1, ioc.Read(0x40));
        ioc.Advance(2);
        Assert.Equal(1, ioc.Read(0x40));
        Assert.Equal(0x20, ioc.Read(0x10) & 0x20);
        ioc.Write(0x14, 0x20);
        ioc.Advance(3);
        Assert.Equal(0, ioc.Read(0x10) & 0x20);
        ioc.Advance(1);
        Assert.Equal(0x20, ioc.Read(0x10) & 0x20);
    }

    [Fact]
    public void IocKartUsesEightDataAndTwoStopBitsAndAcknowledgesReceiveByRead()
    {
        var ioc = new Vl86C410();
        ioc.Reset(cold: false);
        ioc.Write(0x70, 1);
        ioc.Write(0x78, 0);
        byte? transmitted = null;
        ioc.KeyboardTransmitted = value => transmitted = value;
        try
        {
            ioc.Write(4, 0x55);
            Assert.True(ioc.ReceiveKeyboardByte(0xa5));
            ioc.Advance(543);
            Assert.Equal(0, ioc.Read(0x20) & 0xc0);
            ioc.Advance(1);
            Assert.Equal(0xa5, ioc.Read(4));
            Assert.Equal(0, ioc.Read(0x20) & 0x80);
            Assert.True(ioc.KeyboardReceiveBusy);
            ioc.Advance(160);
            Assert.False(ioc.KeyboardReceiveBusy);
            Assert.Equal((byte)0x55, transmitted);
            Assert.Equal(0x40, ioc.Read(0x20) & 0x40);
        }
        finally
        {
            ioc.KeyboardTransmitted = null;
        }
    }

    [Fact]
    public void ContextResumesTimerAndKartAtTheSameDeadlinesWithoutLoadCallbacks()
    {
        var ioc = new Vl86C410(); ioc.Reset(false);
        ioc.Write(0x40, 3); ioc.Write(0x48, 0);
        ioc.Write(0x70, 1); ioc.Write(0x78, 0);
        ioc.Write(4, 0x55); Assert.True(ioc.ReceiveKeyboardByte(0xa5));
        ioc.Advance(543);
        byte[] snapshot = ioc.SaveContext();
        var events = new List<string>();
        ioc.ControlWritten = value => events.Add("control:" + value);
        ioc.KeyboardTransmitted = value => events.Add("tx:" + value);
        ioc.BaudTransitions = count => events.Add("baud:" + count);
        try
        {
            void Resume()
            {
                ioc.Advance(1);
                Assert.Equal(0xa5, ioc.Read(4));
                Assert.Equal(0x20, ioc.Read(0x10) & 0x20);
                ioc.Advance(159);
                Assert.True(ioc.KeyboardReceiveBusy);
                ioc.Advance(1);
                Assert.False(ioc.KeyboardReceiveBusy);
            }
            Resume(); byte[] expected = ioc.SaveContext(); string[] expectedEvents = events.ToArray();
            Assert.Contains("tx:85", expectedEvents);
            for (int repeat = 0; repeat < 3; repeat++)
            {
                events.Clear();
                Assert.True(ioc.CanLoadContext(snapshot)); ioc.LoadContext(snapshot);
                Assert.Empty(events);
                Resume(); Assert.Equal(expectedEvents, events); Assert.Equal(expected, ioc.SaveContext());
            }
            byte[] badFlag = (byte[])snapshot.Clone(); badFlag[44] = 2;
        byte[] beforeBadFlag = ioc.SaveContext();
        Assert.False(ioc.CanLoadContext(badFlag));
        Assert.Throws<ArgumentException>(() => ioc.LoadContext(badFlag));
        Assert.Equal(beforeBadFlag, ioc.SaveContext());
        byte[] invalid = (byte[])snapshot.Clone(); invalid[0] ^= 1;
            Assert.False(ioc.CanLoadContext(invalid));
            Assert.Throws<ArgumentException>(() => ioc.LoadContext(invalid));
            Assert.Equal(expected, ioc.SaveContext());
        }
        finally { ioc.ControlWritten = null; ioc.KeyboardTransmitted = null; ioc.BaudTransitions = null; }
    }
}
