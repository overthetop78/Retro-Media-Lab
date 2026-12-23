using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastStateWriter : DreamcastStateBase, IDisposable
{
    internal DreamcastStateWriter(DreamcastEmulator machine)
        : this(machine, null, long.MaxValue, false) { }

    internal DreamcastStateWriter(DreamcastEmulator machine, Memory<byte>? data, long limit, bool rollback)
        : base(new DreamcastStateBuffer(data, limit), rollback)
    {
        Writer = new BinaryWriter(Buffer);
        DryRun = data is null;
        try
        {
            if (machine.Sh4.Platform.IsConsole)
                Writer.Write((uint)machine.Sh4.Platform.RamSize);
        }
        catch
        {
            Writer.Dispose();
            throw;
        }
    }

    internal BinaryWriter Writer { get; }
    internal bool DryRun { get; }

    public void Dispose() => Writer.Dispose();
}
