using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool DmaMode => (_specification[Hd63463Constants.ModeParameter] & Hd63463Constants.DmaTransfer) != 0;

    public void DmaDone()
    {
        if (_phase == Phase.ReceivingFormatIdentifiers && _drq) { BeginFormatTrack(); return; }
        if (_drq && _phase is Phase.Reading or Phase.Writing or Phase.Comparing)
        {
            if (_phase == Phase.Reading) StopReadDma();
            else QueueWriteBuffer(done: true);
            return;
        }
        if (_phase == Phase.ReadIdentifierBuffer && _drq) { Finish(); return; }
        if (_phase is not (Phase.ReadBuffer or Phase.WriteBuffer) || !_drq) return;
        CompleteBufferDma();
    }
}
