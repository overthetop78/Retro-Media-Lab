namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private SerialState? _serialState;

    private sealed class SerialState
    {
        public readonly byte[] Frame = new byte[RawSectorSize];
        public readonly byte[] Errors = new byte[SerialErrorBytes];
        public bool Csel, Lmsel, Bck, Lrck, Data, C2, Decoding;
        public ushort Shift, ErrorShift, Clocks;
        public int Bits, Position, SyncCount;
        public uint SectorCount;

        public void Reset()
        {
            Shift = ErrorShift = Clocks = 0;
            Bits = Position = SyncCount = 0;
            SectorCount = 0;
            Decoding = false;
            Array.Clear(Frame);
            Array.Clear(Errors);
        }
    }
}
