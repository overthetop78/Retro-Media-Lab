using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.IOC.Common.Services;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.MEMC.Common.Services;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.VIDC.Common.Enums;
using RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.VIDC.Common.Services;
using System.Buffers.Binary;
using RetroMediaLab.Chips.IO.Acorn.Archimedes.Keyboard.Services;
using static RetroMediaLab.Chips.Tests.Shared.Arm26TestCircuits;

namespace RetroMediaLab.Chips.Tests.IO.Acorn.Archimedes.Keyboard;
public sealed class KeyboardTests
{
    [Fact]
    public void KeyboardRequiresBothByteAcknowledgementsAndCommandsCanBeInterleaved()
    {
        var keyboard = CreateKeyboard();
        keyboard.SetInput([0x3c], false, false, false, false, 0, 0);
        keyboard.Advance(20000);
        Assert.Equal(0xc3, KeyboardRead(keyboard));
        keyboard.Write(7);
        Assert.Equal(7, keyboard.Leds);
        keyboard.Write(0x3f);
        Assert.Equal(0xcc, KeyboardRead(keyboard));
        keyboard.Write(0x30);
        Assert.False(keyboard.ScanEnabled);
        keyboard.SetInput([], false, false, false, false, 0, 0);
        keyboard.Advance(20000);
        Assert.False(keyboard.TryTakeTransmit(out _));
        keyboard.Write(0x20);
        Assert.Equal(0x81, KeyboardRead(keyboard));
        keyboard.Write(0x31);
        keyboard.Advance(20000);
        Assert.Equal(0xd3, KeyboardRead(keyboard));
        keyboard.Write(0x3f);
        Assert.Equal(0xdc, KeyboardRead(keyboard));
    }

    [Fact]
    public void KeyboardMouseCountersLockTogetherOnOverflowUntilPacketIsSent()
    {
        var keyboard = CreateKeyboard();
        keyboard.SetInput([], false, false, false, false, 100, -100);
        keyboard.SetInput([], false, false, false, false, -5, 5);
        keyboard.Advance(20000);
        Assert.Equal(63, KeyboardRead(keyboard));
        keyboard.Write(0x3f);
        Assert.Equal(63, KeyboardRead(keyboard));
        keyboard.Write(0x33);
        keyboard.Advance(20000);
        Assert.False(keyboard.TryTakeTransmit(out _));
        keyboard.Write(0x22);
        keyboard.Advance(20000);
        Assert.Equal(0, KeyboardRead(keyboard));
        keyboard.Write(0x3f);
        Assert.Equal(0, KeyboardRead(keyboard));
    }

    [Fact]
    public void KeyboardInvalidAckRestartsProtocolRatherThanInjectingGuestMemory()
    {
        var keyboard = CreateKeyboard();
        keyboard.Write(0x40 | 5);
        Assert.Equal(0xe5, KeyboardRead(keyboard));
        keyboard.Write(0x3f);
        Assert.Equal(0xff, KeyboardRead(keyboard));
        Assert.False(keyboard.ScanEnabled);
    }

    [Fact]
    public void ContextPreservesPendingPairCommandQueueAndMouseMovement()
    {
        var keyboard = CreateKeyboard();
        keyboard.SetInput([0x21], false, false, false, false, 7, -9);
        keyboard.Advance(20000); keyboard.Advance(1000);
        keyboard.Write(0x20); keyboard.Write(0x45); keyboard.Write(5);
        byte[] snapshot = keyboard.SaveContext();
        byte[] Resume()
        {
            var bytes = new List<byte> { KeyboardRead(keyboard) };
            keyboard.Write(0x3f); bytes.Add(KeyboardRead(keyboard));
            keyboard.Write(0x33); bytes.Add(KeyboardRead(keyboard));
            keyboard.Write(0x33); bytes.Add(KeyboardRead(keyboard));
            keyboard.Write(0x33); keyboard.Advance(20000); bytes.Add(KeyboardRead(keyboard));
            keyboard.Write(0x3f); bytes.Add(KeyboardRead(keyboard)); keyboard.Write(0x33);
            return bytes.ToArray();
        }
        byte[] expectedBytes = Resume(), expected = keyboard.SaveContext();
        Assert.Equal(new byte[] { 0xc2, 0xc1, 0x81, 0xe5, 7, 9 }, expectedBytes);
        for (int repeat = 0; repeat < 3; repeat++)
        {
            Assert.True(keyboard.CanLoadContext(snapshot)); keyboard.LoadContext(snapshot);
            Assert.Equal(5, keyboard.Leds);
            Assert.Equal(expectedBytes, Resume()); Assert.Equal(expected, keyboard.SaveContext());
        }
        byte[] badFlag = (byte[])snapshot.Clone(); badFlag[4] = 2;
        byte[] beforeBadFlag = keyboard.SaveContext();
        Assert.False(keyboard.CanLoadContext(badFlag));
        Assert.Throws<ArgumentException>(() => keyboard.LoadContext(badFlag));
        Assert.Equal(beforeBadFlag, keyboard.SaveContext());
        byte[] invalid = (byte[])snapshot.Clone(); invalid[0] ^= 1;
        Assert.False(keyboard.CanLoadContext(invalid)); Assert.Throws<ArgumentException>(() => keyboard.LoadContext(invalid));
        Assert.Equal(expected, keyboard.SaveContext());
    }
}
