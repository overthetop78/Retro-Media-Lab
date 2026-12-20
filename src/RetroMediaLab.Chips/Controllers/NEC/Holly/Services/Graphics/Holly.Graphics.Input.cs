namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    public void GraphicsBindPointingInput(Func<int, bool> isLightGun,
        Func<int, (int X, int Y)> position, Func<bool> lightGunGame, Func<bool> fourPlayerGame) =>
        _graphicsModule.BindPointingInput(isLightGun, position, lightGunGame, fourPlayerGame);
}
