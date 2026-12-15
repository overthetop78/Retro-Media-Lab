namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;
internal sealed class SmpcRtcState
{
    internal readonly byte[] Data = new byte[Smpc.RtcDataLength];
    internal bool Valid;
    internal long Microseconds;
}
