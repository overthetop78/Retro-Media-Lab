using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private readonly IMceBus _bus;
    private readonly MceGraphicsState _graphicsState;
    private readonly BytePageMap _wordRam;
    private readonly Register16[] _registers = new Register16[RegisterCount];
    private readonly byte[] _programRam = new byte[ProgramRamSize];
    private readonly byte[] _wordRam1M = new byte[WordRamSize];
    private readonly byte[] _wordRam2M = new byte[WordRamSize];
    public Register16[] Registers => _registers;
    public byte[] ProgramRam => _programRam;
    public byte[] WordRam1M => _wordRam1M;
    public byte[] WordRam2M => _wordRam2M;
    public Memory<byte>[] WordRam { get; }
    public byte PendingInterrupts { get; set; }
    public byte PendingDmna { get; set; }
    public int Stopwatch { get; set; }
    public int Timer { get; set; }
    public uint ElapsedCycles { get; set; }
}
