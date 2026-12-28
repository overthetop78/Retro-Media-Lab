using Disk = RetroMediaLab.Chips.Tests.Shared.Controllers.Disk;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.HDC.HD63463;

public sealed partial class Hd63463Tests
{
    [Fact]
    public void ContextResumesThePendingDiskReadAndItsBufferedData()
    {
        using var disk = new Disk();
        var controller = Controller(_ => disk);
        Issue(controller, 0x40, Transfer(1, 0, 0, 0, 2));
        WaitDrq(controller);
        byte[] snapshot = controller.SaveContext();
        Assert.True(controller.CanLoadContext(snapshot));
        byte[] data = Read(controller);
        byte[] final = controller.SaveContext();
        int edges = 0;
        controller.InterruptChanged = _ => edges++;
        controller.DataRequestChanged = _ => edges++;
        try
        {
            controller.LoadContext(snapshot);
            Assert.Equal(0, edges);
            Assert.Equal(snapshot, controller.SaveContext());
            Assert.Equal(data, Read(controller));
            Assert.Equal(final, controller.SaveContext());
        }
        finally { controller.InterruptChanged = null; controller.DataRequestChanged = null; }
    }
}
