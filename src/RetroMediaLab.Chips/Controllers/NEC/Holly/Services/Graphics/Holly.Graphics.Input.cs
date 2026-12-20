using System.IO;
using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    private static Func<int, bool> _isLightGun = static _ => false;
    private static Func<int, (int X, int Y)> _pointingPosition = static _ => (-1, -1);
    private static Func<bool> _lightGunGame = static () => false;
    private static Func<bool> _fourPlayerGame = static () => false;

    public static void GraphicsBindPointingInput(Func<int, bool> isLightGun,
        Func<int, (int X, int Y)> position, Func<bool> lightGunGame, Func<bool> fourPlayerGame)
    {
        _isLightGun = isLightGun;
        _pointingPosition = position;
        _lightGunGame = lightGunGame;
        _fourPlayerGame = fourPlayerGame;
    }

    internal static bool GraphicsIsLightGun(int port) => _isLightGun(port);
    internal static (int X, int Y) GraphicsReadPointingPosition(int port) => _pointingPosition(port);
    internal static bool GraphicsIsLightGunGame => _lightGunGame();
    internal static bool GraphicsIsFourPlayerGame => _fourPlayerGame();
}
