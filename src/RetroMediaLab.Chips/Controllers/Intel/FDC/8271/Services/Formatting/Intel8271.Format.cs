using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;
using Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase;
using SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase;
using WritePhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271WritePhase;

namespace RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;

public sealed partial class Intel8271
{
    private static byte SizeCode(int length)
    {
        byte size = 0;
        while ((C.MinimumSectorSize << size) < length && size < 7) size++;
        return size;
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
