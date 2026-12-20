namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelB;

internal sealed partial class BbcMicroModelBBoard
{
    public byte[]? ReadNonvolatileMemory() => null;

    public void WriteNonvolatileMemory(ReadOnlySpan<byte> bytes)
        => throw new InvalidOperationException();
}
