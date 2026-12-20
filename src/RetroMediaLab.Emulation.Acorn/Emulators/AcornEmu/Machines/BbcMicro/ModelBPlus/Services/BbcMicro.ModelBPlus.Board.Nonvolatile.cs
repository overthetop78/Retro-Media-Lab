namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus;

internal sealed partial class BbcMicroModelBPlusBoard
{
    public byte[]? ReadNonvolatileMemory() => null;

    public void WriteNonvolatileMemory(ReadOnlySpan<byte> bytes)
        => throw new InvalidOperationException();
}
