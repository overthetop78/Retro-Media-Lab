using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Tests.CPU.Hitachi.SH4;

public sealed class Sh4SerialFifoRestoreTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public unsafe void RestoringThePortPreservesTheScheduledTransfer(bool active)
    {
        var machine = new Sh4Machine();
        Sh4ContextData raw = default;
        var cpu = machine.Runtime.Context;
        cpu.BindNativeAddress((nuint)(&raw));
        var port = machine.Runtime.AddressSpace.SerialFifoPort;
        try
        {
            port.Initialize();
            using var saved = new MemoryStream();
            using (var writer = new BinaryWriter(saved, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                // Scheduler entries for transmission and break, followed by SCIF state.
                writer.Write(0);
                writer.Write(1234);
                writer.Write(active ? 5678 : -1);
                writer.Write(1);
                writer.Write(0);
                writer.Write(-1);
                writer.Write((ushort)0);
                writer.Write(active ? 1 : 0);
                if (active) writer.Write((byte)0x42);
                writer.Write(0);
                writer.Write(active);
            }
            saved.Position = 0;
            using var reader = new BinaryReader(saved);
            port.Deserialize(reader);
            using var restored = new MemoryStream();
            using (var writer = new BinaryWriter(restored))
                port.Serialize(writer);
            Assert.Equal(saved.ToArray(), restored.ToArray());
        }
        finally
        {
            try { port.Terminate(); }
            finally { cpu.BindNativeAddress(0); }
        }
    }
}
