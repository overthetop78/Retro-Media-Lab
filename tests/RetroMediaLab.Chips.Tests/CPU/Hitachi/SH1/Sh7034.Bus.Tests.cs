using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.Peripherals;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH1;

public sealed class Sh7034BusTests
{
    private sealed class Trace
    {
        public uint Address;
        public uint Value;
        public int Width;
        public int Calls;
        public int Clears;
    }

    private readonly struct Bus(Trace trace) : ISh2Bus
    {
        private uint Read(uint address, int width)
        {
            trace.Address = address;
            trace.Width = width;
            trace.Calls++;
            return 0x12345678;
        }
        private void Write(uint address, uint value, int width)
        {
            trace.Address = address;
            trace.Value = value;
            trace.Width = width;
            trace.Calls++;
        }
        public byte Read8(uint address) => unchecked((byte)Read(address, 8));
        public ushort Read16(uint address) => unchecked((ushort)Read(address, 16));
        public uint Read32(uint address) => Read(address, 32);
        public void Write8(uint address, byte value) => Write(address, value, 8);
        public void Write16(uint address, ushort value) => Write(address, value, 16);
        public void Write32(uint address, uint value) => Write(address, value, 32);
    }

    [Theory]
    [InlineData(0x00001000u)]
    [InlineData(0x09001000u)]
    [InlineData(0x0A001000u)]
    [InlineData(0x0D001000u)]
    [InlineData(0xAE001000u)]
    public void ExternalAccessPreservesAddressWidthAndValue(uint address)
    {
        Trace trace = new();
        Sh7034Peripherals<Bus> chip = new(new(trace), () => false, () => trace.Clears++, (_, _) => { });
        chip.Initialize();
        Assert.Equal(1, trace.Clears);
        Assert.Equal((byte)0x78, chip.Read8(address));
        Assert.Equal((address, 8), (trace.Address, trace.Width));
        Assert.Equal((ushort)0x5678, chip.Read16(address));
        Assert.Equal((address, 16), (trace.Address, trace.Width));
        Assert.Equal(0x12345678u, chip.Read32(address));
        Assert.Equal((address, 32), (trace.Address, trace.Width));
        chip.Write8(address, 0x91);
        Assert.Equal((address, 8, 0x91u), (trace.Address, trace.Width, trace.Value));
        chip.Write16(address, 0x9234);
        Assert.Equal((address, 16, 0x9234u), (trace.Address, trace.Width, trace.Value));
        chip.Write32(address, 0x92345678);
        Assert.Equal((address, 32, 0x92345678u), (trace.Address, trace.Width, trace.Value));
        Assert.Equal(6, trace.Calls);
    }

    [Fact]
    public void InternalRamDoesNotReachTheExternalBus()
    {
        Trace trace = new();
        Sh7034Peripherals<Bus> chip = new(new(trace), () => false, () => trace.Clears++, (_, _) => { });
        chip.Initialize();
        chip.Write32(0x07000004, 0x12345678);
        Assert.Equal(0x12345678u, chip.Read32(0x0F000004));
        chip.Write16(0x07000008, 0x9876);
        Assert.Equal((ushort)0x9876, chip.Read16(0x0F000008));
        chip.Write8(0x0700000A, 0xA5);
        Assert.Equal((byte)0xA5, chip.Read8(0x0F00000A));
        Assert.Equal(0, trace.Calls);
    }
}
