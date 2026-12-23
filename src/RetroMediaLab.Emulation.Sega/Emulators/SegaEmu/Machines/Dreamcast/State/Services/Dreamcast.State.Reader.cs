using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastStateDeserializer : DreamcastStateBase, IDisposable
{
    internal DreamcastStateDeserializer(DreamcastEmulator machine, ReadOnlyMemory<byte> data, bool rollback = false)
        : base(new DreamcastStateBuffer(data), rollback)
    {
        Reader = new BinaryReader(Buffer);
        try
        {
            if (machine.Sh4.Platform.IsConsole && Reader.ReadUInt32() != machine.Sh4.Platform.RamSize)
                throw new DreamcastStateException(DreamcastStateDiagnostics.IncompatibleRamSize);
        }
        catch
        {
            Reader.Dispose();
            throw;
        }
    }

    internal BinaryReader Reader { get; }

    public void Dispose() => Reader.Dispose();
}
