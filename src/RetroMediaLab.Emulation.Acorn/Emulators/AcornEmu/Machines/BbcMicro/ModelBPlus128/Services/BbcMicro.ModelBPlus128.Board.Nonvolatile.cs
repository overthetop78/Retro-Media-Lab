namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus128;

internal sealed partial class BbcMicroModelBPlus128Board
{
    public byte[]? ReadNonvolatileMemory() => null;

    public void WriteNonvolatileMemory(ReadOnlySpan<byte> bytes)
        => throw new InvalidOperationException();
}
