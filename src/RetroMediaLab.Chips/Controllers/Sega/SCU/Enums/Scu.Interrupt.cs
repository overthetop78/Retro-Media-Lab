namespace RetroMediaLab.Chips.Controllers.Sega.SCU;

internal readonly record struct ScuInterrupt(byte Vector, byte Level, byte MaskBit, byte StatusBit, string Name = "")
{
    public static implicit operator int(ScuInterrupt interrupt) => interrupt.Vector;
}
