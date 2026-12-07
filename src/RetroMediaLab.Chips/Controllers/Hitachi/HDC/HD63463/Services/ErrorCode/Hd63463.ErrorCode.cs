namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private uint _lastEccSyndrome;

    private int _lastEccLength;

    private bool _lastEccAvailable;

    private byte _readFieldStatus;

    private void ResetErrorCode()
    {
        _lastEccSyndrome = 0;
        _lastEccLength = 0;
        _lastEccAvailable = false;
    }
}
