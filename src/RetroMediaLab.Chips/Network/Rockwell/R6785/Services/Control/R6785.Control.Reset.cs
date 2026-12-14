using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private void NormalDefaultRegs()
    {
        _statusDirty = true;
        Debug.Assert(_state == R6785OperatingState.Normal);
        Array.Clear(Registers.Data);
        R6785Registers.PowerOnDspRam.CopyTo(DspRam);
        Array.Clear(_dspHighBytes);
        Registers.CEQ = 1;
        Registers.CONF = 0x76;
        Registers.DATA = 1;
        Registers.DTMF = 1;
        Registers.HWRWK = 1;
        Registers.RDLE = 1;
        Registers.RDWK = 1;
        Registers.RLSDE = 1;
        Registers.TDE = 1;
        Registers.TLVL = 9;
        Registers.TDBE = 1;
        _connectState = R6785ConnectionState.Disconnected;
        _lastDialTime = 0;
        _txFifoSize = 0f;
        RxFifo.Clear();
        _v8bisEnabled = false;
        ConfigureStreams();
    }

    public void SetReset(bool asserted)
    {
        _statusDirty = true;
        if (asserted)
        {
            Array.Clear(Registers.Data);
            _state = R6785OperatingState.Reset;
            Debug.WriteLine(SetResetMessage14);
            _bus.SetLineState(false);
        }
        else
        {
            if (_state == R6785OperatingState.Reset)
            {
                Array.Clear(Registers.Data);
                _state = R6785OperatingState.Resetting;
                ControllerTestStart();
                Trace.TraceInformation(SetResetMessage15);
            }
        }
    }
}
