using System.IO;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.SMPC;

public sealed class SmpcContextTests
{
    [Fact]
    public void PendingCommandAndPartialTransferRestoreWithoutCallbacks()
    {
        var bus = new SmpcTestBus();
        bus.Port1.Size = 64;
        for (int i = 0; i < 64; i++) bus.Port1.Data[i] = (byte)i;
        var chip = bus.Create();
        chip.WriteByte(3, 0xD8); chip.WriteByte(0x1F, (byte)SmpcCommand.Intback);
        chip.NotifyVBlankOut(); chip.Execute(300);
        chip.WriteByte(1, 0x80); chip.NotifyVBlankOut(); chip.Execute(10);
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true)) chip.CaptureContext(writer);
        int count = bus.Signals.Count;
        var restored = bus.Create(); stream.Position = 0;
        using (var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true)) restored.RestoreContext(reader);
        Assert.Equal(count, bus.Signals.Count);
        chip.Execute(290); restored.Execute(290);
        for (int i = 0; i < 32; i++) Assert.Equal(SmpcTestBus.Output(chip, i), SmpcTestBus.Output(restored, i));
    }
    [Fact]
    public void SetTimeRestoresItsCapturedParametersAndRemainingDeadline()
    {
        var bus = new SmpcTestBus(); var chip = bus.Create();
        byte[] date = [0x20,0x24,0x11,1,0x12,0,0];
        for(int i=0;i<date.Length;i++) chip.WriteByte((uint)(i*2+1),date[i]);
        SmpcTestBus.Issue(chip,SmpcCommand.SetTime,50);
        using var stream = new MemoryStream();
        using(var writer = new BinaryWriter(stream,System.Text.Encoding.UTF8,true)) chip.CaptureContext(writer);
        var restored = bus.Create(); stream.Position=0;
        using(var reader = new BinaryReader(stream,System.Text.Encoding.UTF8,true)) restored.RestoreContext(reader);
        restored.Execute(67); Assert.Equal(1,restored.ReadByte(0x63));
        restored.Execute(1); Assert.Equal(0,restored.ReadByte(0x63));
        SmpcTestBus.Status(restored); Assert.Equal(0x12,SmpcTestBus.Output(restored,5));
    }
}
