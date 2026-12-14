using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;




namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleAtomiswaveLightGun : MapleLightGun
{
    protected override uint TransformKeyCode(uint keyCode)
    {
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Up | AtomiswaveKey.Down));
        MutualExclusion(ref keyCode, (uint)(AtomiswaveKey.Left | AtomiswaveKey.Right));
        return (keyCode & (uint)AtomiswaveKey.Trigger) == 0 ? ~(uint)AtomiswaveKey.Button0 : uint.MaxValue;
    }

}
