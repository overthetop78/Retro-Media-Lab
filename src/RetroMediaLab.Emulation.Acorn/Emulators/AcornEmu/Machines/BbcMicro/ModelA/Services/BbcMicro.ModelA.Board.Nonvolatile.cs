namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelA;

internal sealed partial class BbcMicroModelABoard
{
    public byte[]? ReadNonvolatileMemory() => null;

    public void WriteNonvolatileMemory(ReadOnlySpan<byte> bytes)
        => throw new InvalidOperationException();
}
