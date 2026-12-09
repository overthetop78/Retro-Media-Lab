
namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private readonly long[] _seekSteps = new long[2];
    private readonly long[] _readBytes = new long[2];
    private readonly long[] _writtenBytes = new long[2];
    public long SeekSteps(int drive) => _seekSteps[drive];
    public long ReadBytes(int drive) => _readBytes[drive];
    public long WrittenBytes(int drive) => _writtenBytes[drive];
}
