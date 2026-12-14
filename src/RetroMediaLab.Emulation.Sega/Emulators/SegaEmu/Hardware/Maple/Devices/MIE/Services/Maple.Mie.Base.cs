using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal abstract unsafe partial class MapleBaseMie : MaplePeripheralBase
{

    static MapleBaseMie() => Encoding.ASCII.GetBytes("315-6149    COPYRIGHT SEGA ENTERPRISES CO,LTD.  1998", JvsId);

}
