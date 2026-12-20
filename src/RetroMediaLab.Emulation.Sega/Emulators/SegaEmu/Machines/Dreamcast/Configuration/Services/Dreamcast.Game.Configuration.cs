using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal static partial void LoadGameSpecificSettings()
    {
        if (Instance.Sh4.Platform.IsConsole)
        {
            DreamcastReios.DiskId();
            string gameId = Encoding.Latin1.GetString(DreamcastReios.IpMetadata.ProductNumber).TrimEnd();
            int terminator = gameId.IndexOf('\0');
            if (terminator >= 0)
                gameId = gameId[..terminator];
            DreamcastSettings.Content.GameId = gameId;
            if (gameId.Length == 0)
                return;
        }

        Instance.ApplyGamePatches();
        DreamcastOptions.SetGameId(DreamcastSettings.Content.GameId);
        Instance.Holly.GraphicsInitCustomTextures();
        DreamcastOptions.Load(true);

        ConfigureSessionOptions();
    }
}
