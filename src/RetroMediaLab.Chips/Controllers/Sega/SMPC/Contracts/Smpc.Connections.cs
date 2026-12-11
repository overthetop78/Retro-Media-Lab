

namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;


public sealed partial class Smpc
{
    public sealed record Connections(
        Func<SmpcState.Region> Cs2GetRegionId,
        Action Cs2GetIp,
        Action StartSlave,
        Action StopSlave,
        Action StartM68k,
        Action StopM68k,
        Action ResetVdp1,
        Action ResetVdp2,
        Action ResetScu,
        Action ResetScsp,
        Action<int> ChangeTiming,
        Action MasterNmi,
        Action<int, int> SendMasterInterrupt,
        Action SendSystemManagerInterrupt,
        Func<int> FrameCounter,
        Func<bool> MovieActive,
        SmpcState.PortData Port1,
        SmpcState.PortData Port2,
        Action FlushPort1,
        Action FlushPort2,
        Action MarkFramePolled);
}
