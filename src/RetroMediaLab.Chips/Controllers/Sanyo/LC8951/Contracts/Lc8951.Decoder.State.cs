namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private struct DecoderState
    {
        public Lc8951DecoderMode Mode;
        public Lc8951SectorFormat Format;
        public byte Phase;
        public byte Control0;
        public byte Control1;
        public byte SyncStatus;
        public byte WordStatus;
        public byte RawMode;
        public byte RawForm;
        public ushort Pointer;
        public ushort CorrectedSymbols;
        public int Deadline;
        public int BlockCycle;
        public int BlockRemainder;
        public bool Active;
        public bool HasBlock;
        public bool NoCorrection;
        public bool CrcValid;
        public bool MissingEdc;
        public bool EdcEnabled;
    }

    private DecoderState _decoder;
    private byte[]? _decoderSector;
    private byte[]? _erasureRam;
}
