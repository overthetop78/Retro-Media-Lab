namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
internal readonly record struct ScuInterrupt(byte Vector, byte Level, ushort Mask, uint StatusBit);
