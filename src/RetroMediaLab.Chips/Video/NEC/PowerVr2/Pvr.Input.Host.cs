namespace RetroMediaLab.Chips.Video.NEC.PowerVr2;

public static partial class PvrMachineLink
{
    private static Func<int, bool> _isLightGun = static _ => false;
    private static Func<int, (int X, int Y)> _pointingPosition = static _ => (-1, -1);
    private static Func<bool> _lightGunGame = static () => false;
    private static Func<bool> _fourPlayerGame = static () => false;

    public static void BindPointingInput(Func<int, bool> isLightGun,
        Func<int, (int X, int Y)> position, Func<bool> lightGunGame, Func<bool> fourPlayerGame)
    {
        _isLightGun = isLightGun;
        _pointingPosition = position;
        _lightGunGame = lightGunGame;
        _fourPlayerGame = fourPlayerGame;
    }

    internal static bool IsLightGun(int port) => _isLightGun(port);
    internal static (int X, int Y) ReadPointingPosition(int port) => _pointingPosition(port);
    internal static bool IsLightGunGame => _lightGunGame();
    internal static bool IsFourPlayerGame => _fourPlayerGame();
}
