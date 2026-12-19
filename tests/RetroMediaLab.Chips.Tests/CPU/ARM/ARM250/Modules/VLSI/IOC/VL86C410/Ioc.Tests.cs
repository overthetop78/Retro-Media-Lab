using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.IOC.VL86C410.Services;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.IOC.Common.Services;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.MEMC.Common.Services;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.VIDC.Common.Enums;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.VIDC.Common.Services;
using System.Buffers.Binary;
using RetroMediaLab.Chips.IO.Acorn.Archimedes.Keyboard.Services;
using static RetroMediaLab.Chips.Tests.Shared.Arm26TestCircuits;

namespace RetroMediaLab.Chips.Tests.CPU.ARM.ARM250.Modules.VLSI.IOC.Common;
public sealed class IocTests
{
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
