namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

internal static unsafe partial class GdRom
{
    private sealed partial class BusBinding
    {
        public bool HasPendingSectors => _readParameters.RemainingSectors != 0;
        public uint BufferedDmaBytes => Dma.Size;
        public uint CurrentReadFad => _readParameters.StartSector;
        public ReadOnlySpan<byte> ReadDma(uint maximumBytes)
        {
            Dma.Fill(ref _readParameters);
            return Dma.Read(Math.Min(Dma.Size, maximumBytes));
        }
        public void CompleteDma() => SetState(DriveState.ProcessPacketDone);
    }
}
