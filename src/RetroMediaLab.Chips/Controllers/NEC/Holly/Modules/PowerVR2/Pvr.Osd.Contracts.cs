using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using System;


namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static unsafe partial class PvrOsd
{
    internal static bool CrosshairNeeded(PvrGraphicsModule module, int port)
    {
        if (port < 0 || port >= 4)
            return false;
        if (module.CrosshairColor[port] == 0)
            return false;
        if (module.IsArcade)
        {
            if (!module.IsLightGunGame || (port >= 2 && !module.IsFourPlayerGame))
                return false;
        }
        else if (!module.IsLightGun(port))
        {
            return false;
        }
        return true;
    }

}
