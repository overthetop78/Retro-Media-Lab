using RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Services;
namespace RetroMediaLab.Chips.Tests.IO.Intel.MCS80.Chip8255;
public sealed partial class Ppi8255Tests
{
    [Theory]
    [InlineData(0x80)] [InlineData(0x9b)] [InlineData(0xb4)] [InlineData(0xc0)]
    public void ContextRestoresHeldBusAndHandshakeStateWithoutNotifications(int control)
    {
        var ppi = new Ppi8255();
        int notifications = 0;
        ppi.ReadPortA = () => 0xa5;
        ppi.Write(3, (byte)control); ppi.Write(0, 0x39);
        ppi.SetPortCInput(0xdf);
        ppi.SetBus(false, true, false, 1, 0x5a);
        byte[] expected = ppi.SaveContext();
        ppi.PortADriveChanged = (_, _) => notifications++;
        ppi.PortBDriveChanged = (_, _) => notifications++;
        ppi.PortCDriveChanged = (_, _) => notifications++;
        ppi.InterruptAChanged = _ => notifications++;
        ppi.InterruptBChanged = _ => notifications++;
        ppi.LoadContext(expected);
        Assert.Equal(0, notifications); Assert.Equal(expected, ppi.SaveContext());
        ppi.SetBus(true, true, true, 1, 0);
        var finished = ppi.SaveContext();
        ppi.LoadContext(expected); ppi.SetBus(true, true, true, 1, 0);
        Assert.Equal(finished, ppi.SaveContext());
        for (int length = 0; length < expected.Length; length++)
        {
            Assert.False(ppi.CanLoadContext(expected.AsSpan(0, length)));
            Assert.Throws<System.IO.InvalidDataException>(() => ppi.LoadContext(expected.AsSpan(0, length)));
            Assert.Equal(finished, ppi.SaveContext());
        }
        var invalid = (byte[])expected.Clone(); invalid[0] ^= 0xff;
        Assert.False(ppi.CanLoadContext(invalid));
        Assert.Throws<System.IO.InvalidDataException>(() => ppi.LoadContext(invalid));
        Assert.Equal(finished, ppi.SaveContext());
    }

    [Fact]
    public void PpiDirectionsAndBitCommandsKeepInputsSeparateFromOutputLatches()
    {
        var ppi = new Ppi8255
        {
            ReadPortA = () => 0x55,
            ReadPortB = () => 0xaa,
            ReadPortC = () => 0xf0
        };
        Assert.Equal(0x55, ppi.Read(0));
        ppi.Write(3, 0x8a);
        ppi.Write(0, 0x12);
        ppi.Write(1, 0x34);
        ppi.Write(2, 0x05);
        Assert.Equal(0x12, ppi.Read(0));
        Assert.Equal(0xaa, ppi.Read(1));
        Assert.Equal(0xf5, ppi.Read(2));
        ppi.Write(3, 0x03);
        Assert.Equal(0xf7, ppi.Read(2));
        ppi.Write(3, 0x00);
        Assert.Equal(0xf6, ppi.Read(2));
        ppi.Write(3, 0x80);
        Assert.Equal(0, ppi.Read(0));
        Assert.Equal(0, ppi.Read(2));
    }
}
