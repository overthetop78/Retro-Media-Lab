using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private readonly byte[] _tracks = new byte[2];
    private readonly int[] _physicalTracks = new int[Intel8271Constants.DriveCount];

    private static void ValidateDrive(int drive) =>
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)drive, (uint)Intel8271Constants.DriveCount);
}
