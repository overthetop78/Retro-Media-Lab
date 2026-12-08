using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private bool DmaBusCycleDisabled(Sh7095BusCycleType type) =>
        type is Sh7095BusCycleType.DmaRead or Sh7095BusCycleType.DmaWrite or Sh7095BusCycleType.DmaSingleRead or Sh7095BusCycleType.DmaSingleWrite
        && ((_io[0x1b3] & 1) == 0 || (_io[0x18f + (_dmaTransaction.Channel << 4)] & 1) == 0);

    private bool DmaBusRequestStopped(Sh7095BusCycleType type) =>
        type == Sh7095BusCycleType.DmaWrite ? DmaBusCycleDisabled(type)
        : type is Sh7095BusCycleType.DmaRead or Sh7095BusCycleType.DmaSingleRead or Sh7095BusCycleType.DmaSingleWrite
            && ((_io[0x1b3] & 7) != 1 || (_io[0x18f + (_dmaTransaction.Channel << 4)] & 3) != 1);

    private void AbandonDma()
    {
        _dmaTransaction = default;
        _dmaAccess = Sh7095DmaAccess.Internal; _dmaBurstOwned = false;
        ResetDackPins();
    }
}
