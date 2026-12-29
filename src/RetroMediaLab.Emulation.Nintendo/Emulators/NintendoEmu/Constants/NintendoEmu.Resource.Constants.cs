namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Constants;

/// <summary>Clés partagées des libellés utilisés par plusieurs machines Nintendo.</summary>
internal static class NintendoEmuResourceConstants
{
    internal const string SharedPrefix = "Emulation.Nintendo.Common.";
    internal const string Options = "Options.Title";
    internal const string Pad1 = SharedPrefix + "Pad1", Pad2 = SharedPrefix + "Pad2";
    internal const string Reset = "Common.Reset";
    internal const string Revision = "Controllers.Revision", Game = SharedPrefix + "Game";
    internal const string Doubles = SharedPrefix + "Doubles", SmallLeftPaddle = SharedPrefix + "SmallLeftPaddle";
    internal const string SmallRightPaddle = SharedPrefix + "SmallRightPaddle", FastBall = SharedPrefix + "FastBall";
    internal const string Logic = SharedPrefix + "Logic";
    internal const string Down = "Emulation.Controller.Action.Down", Right = "Emulation.Controller.Action.Right";
    internal const string Serve = "Controllers.Serve", Pass = "Controllers.Pass", Place = "Controllers.Place";
}
