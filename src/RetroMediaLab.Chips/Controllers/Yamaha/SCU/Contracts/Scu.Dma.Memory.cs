namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public delegate Span<byte> ScuDmaBuffer(uint address, byte memoryType);
public sealed record ScuDmaMemory(ScuDmaBuffer GetBuffer, Func<uint, uint, bool> TryCopyCd, Action<uint, uint> NotifySoundRamWrite);
