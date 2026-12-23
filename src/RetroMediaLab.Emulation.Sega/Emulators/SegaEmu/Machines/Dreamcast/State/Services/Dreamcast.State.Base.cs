namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal abstract class DreamcastStateBase(DreamcastStateBuffer buffer, bool rollback)
{
    internal long Size => Buffer.Position;
    internal bool Rollback { get; } = rollback;
    private protected DreamcastStateBuffer Buffer { get; } = buffer;
}

