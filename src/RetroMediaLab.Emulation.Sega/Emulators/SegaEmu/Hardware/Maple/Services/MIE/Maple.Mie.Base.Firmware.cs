namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract unsafe partial class MapleBaseMie
{
    private byte[]? _firmwareRam;

    private static readonly byte[] JvsId = new byte[IdentityCapacity];

    protected virtual void FirmwareLoaded(uint hash)
    {
    }
}

internal sealed unsafe partial class MapleMieImpl
{
    protected override void FirmwareLoaded(uint hash)
    {
        _hotd2p = hash == Hotd2FirmwareHash;

        _crazyMode =
            hash is CrazyFirmwareHash or AlternateCrazyFirmwareHash
            || _hotd2p;

        for (int i = 0; i < JvsNodeCount; i++)
            _repeatRequests[i, 0] = 0;
    }
}
