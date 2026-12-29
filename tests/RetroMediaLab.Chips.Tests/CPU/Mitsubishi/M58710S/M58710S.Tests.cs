using System.Numerics;
using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Interfaces;
using Cpu = RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Services.M58710S;

namespace RetroMediaLab.Chips.Tests.CPU.Mitsubishi.M58710S;

public sealed class M58710STests
{
    [Fact]
    public void ArithmeticMatches8080FlagsForEveryOperandAndCarry()
    {
        var bus = new Bus(); var cpu = new Cpu(bus);
        var initial = cpu.CaptureContext();
        for (var operation = 0; operation < 8; operation++)
        for (var carry = 0; carry < 2; carry++)
        for (var a = 0; a < 256; a++)
        for (var b = 0; b < 256; b++)
        {
            bus.Memory[0] = (byte)(0x80 | operation << 3);
            cpu.RestoreContext(initial with { A = (byte)a, B = (byte)b, Flags = (byte)(2 | carry) });
            cpu.Step(); var actual = cpu.CaptureContext();
            var inputCarry = operation is 1 or 3 ? carry : 0;
            var result = operation switch { 0 or 1 => a + b + inputCarry, 2 or 3 or 7 => a - b - inputCarry,
                4 => a & b, 5 => a ^ b, _ => a | b };
            var value = (byte)result;
            var flags = SignZeroParity(value);
            if (operation is 0 or 1)
            {
                if (result > 255) flags |= 1;
                if ((a & 15) + (b & 15) + inputCarry > 15) flags |= 16;
            }
            else if (operation is 2 or 3 or 7)
            {
                if (result < 0) flags |= 1;
                // L'8080 expose la retenue interne de la soustraction, inversée par rapport à l'emprunt du demi-octet.
                if ((a & 15) - (b & 15) - inputCarry >= 0) flags |= 16;
            }
            else if (operation == 4 && ((a | b) & 8) != 0) flags |= 16;
            Assert.Equal(operation == 7 ? (byte)a : value, actual.A);
            Assert.Equal(flags, actual.Flags);
            Assert.Equal((ushort)1, actual.ProgramCounter);
        }
    }

    [Fact]
    public void DecimalAdjustAddsEveryPairOfPackedDecimalValues()
    {
        var bus = new Bus(); var cpu = new Cpu(bus); var initial = cpu.CaptureContext();
        bus.Memory[0] = 0x80; bus.Memory[1] = 0x27;
        for (var a = 0; a < 100; a++)
        for (var b = 0; b < 100; b++)
        {
            cpu.RestoreContext(initial with { A = Bcd(a), B = Bcd(b) }); cpu.Step(); cpu.Step();
            var result = cpu.CaptureContext();
            Assert.Equal(Bcd((a + b) % 100), result.A);
            Assert.Equal(a + b >= 100, (result.Flags & 1) != 0);
        }
    }

    [Fact]
    public void InterruptWaitsForInstructionAfterEnableAndWakesHalt()
    {
        var bus = new Bus(); var cpu = new Cpu(bus);
        bus.Memory[0] = 0xfb; bus.Memory[1] = 0x76;
        cpu.RestoreContext(cpu.CaptureContext() with { StackPointer = 0x4000 });
        cpu.SetInterruptLine(true);
        cpu.Step(); Assert.Equal((ushort)1, cpu.CaptureContext().ProgramCounter);
        cpu.Step(); Assert.True(cpu.CaptureContext().Halted);
        Assert.Equal(11, cpu.Step());
        var context = cpu.CaptureContext();
        Assert.False(context.Halted); Assert.False(context.InterruptEnabled);
        Assert.Equal((ushort)0x38, context.ProgramCounter);
        Assert.Equal((ushort)0x3ffe, context.StackPointer);
        Assert.Equal(2, bus.Memory[0x3ffe]); Assert.Equal(0, bus.Memory[0x3fff]);
    }

    private static byte Bcd(int value) => (byte)(value / 10 * 16 + value % 10);
    private static byte SignZeroParity(byte value) => (byte)(2 | (value & 128)
        | (value == 0 ? 64 : 0) | (BitOperations.PopCount((uint)value) % 2 == 0 ? 4 : 0));
    private sealed class Bus : IM58710SBus
    {
        internal byte[] Memory { get; } = new byte[65536];
        public byte ReadMemory(ushort address) => Memory[address];
        public void WriteMemory(ushort address, byte value) => Memory[address] = value;
        public byte ReadPort(byte port) => 0xff;
        public void WritePort(byte port, byte value) { }
    }
}
