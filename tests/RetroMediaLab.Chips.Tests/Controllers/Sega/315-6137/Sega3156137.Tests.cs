using RetroMediaLab.Chips.Controllers.Sega.Chip3156137;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega;

public sealed class Sega3156137Tests
{
    [Fact]
    public void FiveAddressLinesAndSignalsAreIndependentBetweenInstances()
    {
        var firstBus = new Bus();
        var secondBus = new Bus();
        var first = new Sega3156137(firstBus);
        var second = new Sega3156137(secondBus);
        for (byte address = 0; address < 32; address++)
        {
            first.WriteRegister(address, (byte)(address + 1));
            Assert.Equal(address + 1, first.ReadRegister(address));
            Assert.Equal(0, second.ReadRegister(address));
        }
        Assert.Equal(32, first.ReadRegister(0xff));
        first.SetModemReset(true);
        first.SetModemInterrupt(true);
        Assert.True(firstBus.Reset);
        Assert.True(firstBus.Interrupt);
        Assert.False(secondBus.Reset);
        Assert.False(secondBus.Interrupt);
        first.SetModemReset(false);
        first.SetModemInterrupt(false);
        Assert.False(firstBus.Reset);
        Assert.False(firstBus.Interrupt);
    }

    private sealed class Bus : ISega3156137Bus
    {
        private readonly byte[] _registers = new byte[32];
        public bool Reset { get; private set; }
        public bool Interrupt { get; private set; }
        public byte ReadModemRegister(byte address) => _registers[address];
        public void WriteModemRegister(byte address, byte value) => _registers[address] = value;
        public void SetModemReset(bool asserted) => Reset = asserted;
        public void SetInterrupt(bool asserted) => Interrupt = asserted;
    }
}
