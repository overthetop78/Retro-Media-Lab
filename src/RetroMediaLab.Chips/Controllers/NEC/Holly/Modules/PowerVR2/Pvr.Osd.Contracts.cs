using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System;


namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static unsafe partial class PvrOsd
{
    internal static bool CrosshairNeeded(int port)
    {
        if (port < 0 || port >= 4)
            return false;
        if (HollyChip.GraphicsCrosshairColor[port] == 0)
            return false;
        if (HollyChip.GraphicsIsArcade)
        {
            if (!PvrRuntime.IsLightgunGame || (port >= 2 && !PvrRuntime.IsFourPlayerGame))
                return false;
        }
        else if (!HollyChip.GraphicsIsLightGun(port))
        {
            return false;
        }
        return true;
    }

}
