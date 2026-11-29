namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationPeripheralScreen(int Port, int Slot, int Width, int Height, ReadOnlyMemory<byte> GrayscalePixels);
