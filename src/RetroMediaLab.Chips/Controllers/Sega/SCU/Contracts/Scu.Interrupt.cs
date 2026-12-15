namespace RetroMediaLab.Chips.Controllers.Sega.SCU;
internal readonly record struct ScuInterrupt(byte Vector, byte Level, ushort Mask, uint StatusBit);
