using Intel8271Constants = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;
using WritePhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271WritePhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    [System.Runtime.CompilerServices.MethodImpl(
        System.Runtime.CompilerServices.MethodImplOptions
            .AggressiveInlining)]
    private static byte SizeCode(int length)
    {
        if (length <= Intel8271Constants.MinimumSectorSize)
            return 0;

        int size = System.Numerics.BitOperations.Log2(
            (uint)(length - 1)) - 6;

        return (byte)Math.Min(size, 7);
    }

    private void StartSerialFormat()
    {
        ResetSerialRead();
        SetPhase(Phase.Format);
        _serialPhase = SerialPhase.WaitFormatIndex;
        _writePhase = WritePhase.WaitIndex;
        _buffer = [];
    }
}
