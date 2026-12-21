namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

internal sealed unsafe partial class GdRom
{
    private sealed partial class BusBinding
    {
        public bool HasPendingSectors => _drive._readParameters.RemainingSectors != 0;
        public uint BufferedDmaBytes => _drive.Dma.Size;
        public uint CurrentReadFad => _drive._readParameters.StartSector;
        public ReadOnlySpan<byte> ReadDma(uint maximumBytes)
        {
            _drive.Dma.Fill(ref _drive._readParameters);
            return _drive.Dma.Read(Math.Min(_drive.Dma.Size, maximumBytes));
        }
        public void CompleteDma() => _drive.SetState(DriveState.ProcessPacketDone);
    }
}
