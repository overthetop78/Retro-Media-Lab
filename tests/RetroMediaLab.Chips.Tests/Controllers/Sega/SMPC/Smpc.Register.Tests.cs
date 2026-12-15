using System.IO;
using RetroMediaLab.Chips.Controllers.Sega.SMPC;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega.SMPC;

public sealed class SmpcRegisterTests
{
    [Fact]
    public void ReadOnlyRegistersAndSetOnlyFlagAreEnforced()
    {
        var chip = new SmpcTestBus().Create();
        chip.WriteByte(0x21, 0xAA);
        chip.WriteByte(0x61, 0xAA);
        Assert.Equal(0, chip.ReadByte(0x21));
        Assert.Equal(0, chip.ReadByte(0x61));
        chip.WriteByte(0x63, 0);
        Assert.Equal(0, chip.ReadByte(0x63));
        chip.WriteByte(0x63, 1);
        chip.WriteByte(0x63, 0);
        Assert.Equal(1, chip.ReadByte(0x63));
        chip.WriteByte(0, 0xFF);
        Assert.Equal(0, chip.ReadByte(0));
        chip.WriteWord(0x21, 0xFFFF);
        Assert.Equal(0, chip.ReadWord(0x21));
        Assert.Equal(0u, chip.ReadLong(0x21));
    }

    [Theory]
    [InlineData(0x75, 0x79)]
    [InlineData(0x77, 0x7B)]
    public void BothPortsEchoOnlyOutputPins(uint data, uint direction)
    {
        var bus = new SmpcTestBus();
        bus.Port1.Data[0] = bus.Port2.Data[0] = 0xF0;
        var chip = bus.Create();
        chip.WriteByte(0x7D, (byte)(data == 0x75 ? 1 : 2));
        chip.WriteByte(direction, 0xFF);
        chip.WriteByte(data, 0xA5);
        Assert.Equal(0x25, chip.ReadByte(data));
        chip.WriteByte(direction, 0);
        Assert.Equal(0x7F, chip.ReadByte(data));
    }
    [Theory]
    [InlineData(0x75,0x79,0x7D,1)]
    [InlineData(0x77,0x7B,0x7D,2)]
    public void DirectInputPinsTrackCurrentPeripheralState(uint data,uint direction,uint selection,byte portBit)
    {
        var bus=new SmpcTestBus(); bus.Port1.Data[0]=bus.Port2.Data[0]=0xF1;
        bus.Port1.Data[1]=bus.Port2.Data[1]=0x02;
        var chip=bus.Create(); chip.WriteByte(selection,portBit); chip.WriteByte(direction,0x40); chip.WriteByte(data,0);
        bus.Port1.Data[2]=bus.Port2.Data[2]=0xA0;
        Assert.Equal(0x3A,chip.ReadByte(data));
        bus.Port1.Data[2]=bus.Port2.Data[2]=0x50;
        Assert.Equal(0x35,chip.ReadByte(data));
    }
}
