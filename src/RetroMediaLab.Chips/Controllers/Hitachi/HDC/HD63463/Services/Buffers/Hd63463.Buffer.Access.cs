using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void BeginBufferAccess(int length)
    {
        if (length != Hd63463Constants.BufferParameterLength)
        {
            Finish(Hd63463Constants.InvalidParameter);
            return;
        }
        var pointer = ParameterWord(0);
        if ((pointer & Hd63463Constants.BufferReservedMask) != 0 || (pointer & Hd63463Constants.BufferPointerAlignmentMask) != 0)
        {
            Finish(Hd63463Constants.InvalidParameter);
            return;
        }
        _buffer = (pointer & Hd63463Constants.BufferSelect) == 0 ? 0 : 1;
        _bufferOffset = pointer & Hd63463Constants.BufferOffsetMask;
        _phase = Phase.OpeningBuffer;
        _status |= Hd63463Constants.Busy;
        var cycles = _command is Command.OpenBufferRead or Command.OpenBufferWrite
            ? Hd63463Constants.OpenBufferCycles : Hd63463Constants.BufferDmaCycles;
        _delay = ControllerCycles(cycles);
    }

    private void OpenBuffer()
    {
        _phase = _command switch
        {
            Command.OpenBufferRead => Phase.OpenReadBuffer,
            Command.OpenBufferWrite => Phase.OpenWriteBuffer,
            Command.BufferToMemory => Phase.ReadBuffer,
            _ => Phase.WriteBuffer
        };
        // PIO has completed its command, but DTR remains connected to the buffer
        // until Recall. DMA is completed only by the external DONE input.
        if (_phase is Phase.OpenReadBuffer or Phase.OpenWriteBuffer) _status = Hd63463Constants.ParameterReject;
        else SetDrq(true);
        UpdateInterrupt();
    }

    private void CompleteBufferDma()
    {
        SetDrq(false);
        _phase = Phase.Idle;
        _status = Hd63463Constants.ParameterReject | Hd63463Constants.CommandEnd;
        _parameterRead = _parameterWrite = 0;
        UpdateInterrupt();
    }
}
