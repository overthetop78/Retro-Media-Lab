namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private void UpdateRxFifoStatus()
    {
        if (RxFifo.Count != 0)
        {
            Registers.RBUFFER = RxFifo.Peek();
            Registers.RDBF = (byte)(RxFifo.Count >= R6785Registers.RxFifoTrigger[(DspRam[DspReceiveFIFOTriggerLevelAddress] >> 6) & 3] ? 1 : 0);
            if (Registers.FIFOEN != 0)
                SetStatusBit(R6785Registers.DetectionStatusRegister, R6785Registers.RXFNEShift, true);
            SetStatusBit(R6785Registers.ReceiveStatusRegister, R6785Registers.RXHFShift, RxFifo.Count >= 8);
        }
        else
        {
            Registers.RDBF = 0;
            if (Registers.FIFOEN != 0)
                SetStatusBit(R6785Registers.DetectionStatusRegister, R6785Registers.RXFNEShift, false);
            SetStatusBit(R6785Registers.ReceiveStatusRegister, R6785Registers.RXHFShift, false);
        }
    }
}
