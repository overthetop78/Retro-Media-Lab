using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    private byte _selfRefreshAreas;
    private static bool IsMemoryCommand(Sh7095BusCycleType type) => type is >= Sh7095BusCycleType.Refresh and <= Sh7095BusCycleType.SelfRefreshExit;

    private static byte RefreshAreas(ushort bcr1, bool self) => (bcr1 & 7) switch
    {
        1 or 3 => 8, 2 when !self => 8, 4 => 4, 5 => 12, _ => 0
    };

    private byte DesiredSelfRefreshAreas => _busSlave == true || (Io32(0x1ec) & 12) != 12
        ? (byte)0 : RefreshAreas((ushort)Io32(0x1e0), true);

    private bool MemoryCommandPending => _physicalBus is not null && !_physicalReplyPending && _pendingBusReset == 0 && !PhysicalDmaOwnsBus
        && (_selfRefreshAreas != DesiredSelfRefreshAreas
            || _refreshPending && AutomaticRefreshEnabled && RefreshAreas((ushort)Io32(0x1e0), false) != 0);

    private bool BeginPendingMemoryCommand()
    {
        if (!MemoryCommandPending) return false;
        byte desired = DesiredSelfRefreshAreas;
        if (_selfRefreshAreas != desired)
            BeginMemoryCommand(_selfRefreshAreas != 0 ? Sh7095BusCycleType.SelfRefreshExit : Sh7095BusCycleType.SelfRefreshEnter,
                _selfRefreshAreas != 0 ? _selfRefreshAreas : desired, 0);
        else BeginMemoryCommand(Sh7095BusCycleType.Refresh, RefreshAreas((ushort)Io32(0x1e0), false), 0);
        return true;
    }

}
