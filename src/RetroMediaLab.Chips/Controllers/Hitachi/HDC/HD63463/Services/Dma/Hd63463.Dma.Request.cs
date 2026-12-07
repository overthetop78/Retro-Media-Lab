using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool _drq;

    public bool Drq => _drq;

    private void SetDrq(bool value)
    {
        if (_drq == value) return;
        _drq = value;
        DataRequestChanged?.Invoke(value);
    }

    public Action<bool>? DataRequestChanged { get; set; }

    private bool DmaRequestPending => Busy && (_phase switch
    {
        Phase.Reading => !_recordDmaDone && _readyBuffers[_buffer],
        Phase.Writing or Phase.Comparing => _writeReady && !_recordDmaDone
            && _hostChunksRemaining > 0 && !_readyBuffers[_buffer],
        Phase.ReadBuffer or Phase.WriteBuffer or Phase.ReadIdentifierBuffer => true,
        Phase.ReceivingFormatIdentifiers => true,
        _ => false
    });
}
