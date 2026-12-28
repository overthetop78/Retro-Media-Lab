using static RetroMediaLab.Chips.Tests.IO.MOS.MCS6500.Chip6551.Mos6551TestSignals;

namespace RetroMediaLab.Chips.Tests.IO.MOS.MCS6500.Chip6551;

public sealed class Mos6551ContextTests
{
    [Fact]
    public void ContextResumesAnActiveSerialFrameWithoutPublishingFakeEdges()
    {
        var chip = Device();
        chip.Write(0, 0xa5);
        Tx(chip, 25);
        byte[] snapshot = chip.SaveContext();
        var expected = new List<(bool, bool, bool)>();
        for (int tick = 0; tick < 200; tick++) { Tx(chip); expected.Add((chip.Txd, chip.Irq, chip.ReceiveClockOutput)); }
        byte[] final = chip.SaveContext();
        int edges = 0;
        chip.TransmitChanged = _ => edges++;
        chip.InterruptChanged = _ => edges++;
        chip.ReceiveClockChanged = _ => edges++;
        try
        {
            Assert.True(chip.CanLoadContext(snapshot));
            chip.LoadContext(snapshot);
            Assert.Equal(0, edges);
            Assert.Equal(snapshot, chip.SaveContext());
            foreach (var level in expected) { Tx(chip); Assert.Equal(level, (chip.Txd, chip.Irq, chip.ReceiveClockOutput)); }
            Assert.Equal(final, chip.SaveContext());
        }
        finally { chip.TransmitChanged = null; chip.InterruptChanged = null; chip.ReceiveClockChanged = null; }
    }
}
