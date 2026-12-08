namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private void ResetBsc()
    {
        SetIo32(0x1e0, 0x03f0);
        SetIo32(0x1e4, 0x00fc);
        SetIo32(0x1e8, 0xaaff);
        SetIo32(0x1ec, 0);
        SetIo32(0x1f0, 0);
        SetIo32(0x1f4, 0);
        SetIo32(0x1f8, 0);
        if (_busSlave == true)
            _io[0x1e2] |= 0x80;
        _refreshCompareRead = false;
        _refreshPending = false;
        _refreshRemainder = 0;
    }
}
