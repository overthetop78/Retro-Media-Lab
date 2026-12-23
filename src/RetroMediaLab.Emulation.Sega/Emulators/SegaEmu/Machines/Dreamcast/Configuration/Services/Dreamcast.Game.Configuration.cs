using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal void LoadGameSpecificSettings()
    {
        if (Sh4.Platform.IsConsole)
        {
            Reios.DiskId();
            string gameId = Encoding.Latin1.GetString(Reios.IpMetadata.ProductNumber).TrimEnd();
            int terminator = gameId.IndexOf('\0');
            if (terminator >= 0)
                gameId = gameId[..terminator];
            Settings.Content.GameId = gameId;
            if (gameId.Length == 0)
                return;
        }

        ApplyGamePatches();
        Options.SetGameId(Settings.Content.GameId);
        Holly.GraphicsInitCustomTextures();
        Options.SetPerGameMode(true);

        ConfigureSessionOptions();
    }
}
