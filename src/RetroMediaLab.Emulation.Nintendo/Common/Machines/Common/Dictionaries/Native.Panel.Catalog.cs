using ManholeControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole.Functions.ManholeInputFunctions;
using ManholeSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole.Constants.ManholeConstants;
using HelmetControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet.Functions.HelmetInputFunctions;
using HelmetSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet.Constants.HelmetConstants;
using LionControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Functions.LionInputFunctions;
using LionSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Constants.LionConstants;
using VerminControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Functions.VerminInputFunctions;
using VerminSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Constants.VerminConstants;
using FireControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Functions.FireInputFunctions;
using FireSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Constants.FireConstants;
using JudgeControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Functions.JudgeInputFunctions;
using JudgeSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Constants.JudgeConstants;
using FlagmanControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Functions.FlagmanInputFunctions;
using FlagmanSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Constants.FlagmanConstants;
using BallControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Functions.BallInputFunctions;
using BallSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants.BallConstants;
using ComputerControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Functions.ComputerTvGameInputFunctions;
using ComputerSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameConfigurationConstants;
using BlockControls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Functions.BlockKuzushiInputFunctions;
using BlockSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiConfigurationConstants;
using Racing112Controls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Functions.Racing112InputFunctions;
using Racing112Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112ConfigurationConstants;
using ColorTvGame6Controls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Functions.ColorTvGame6InputFunctions;
using ColorTvGame15Controls = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Functions.ColorTvGame15InputFunctions;
using ColorTvGame6Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Constants.ColorTvGame6ConfigurationConstants;
using ColorTvGame15Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants.ColorTvGame15ConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Dictionaries;

/// <summary>Raccordements des commandes natives ; une déclaration complète par machine.</summary>
internal static class NativePanelCatalog
{
    internal static IReadOnlyDictionary<string, NativeInputPanel> All { get; } =
        new Dictionary<string, NativeInputPanel>(StringComparer.Ordinal)
        {
            [ModelConstants.GameWatchBall] = new(BallSettings.OptionsGroup, BallControls.Prepare,
                BallControls.Definitions, BallControls.TabName, BallControls.VisualId),
            [ModelConstants.GameWatchManhole] = new(ManholeSettings.OptionsGroup, ManholeControls.Prepare,
                ManholeControls.Definitions, ManholeControls.TabName, ManholeControls.VisualId),
            [ModelConstants.GameWatchHelmet] = new(HelmetSettings.OptionsGroup, HelmetControls.Prepare,
                HelmetControls.Definitions, HelmetControls.TabName, HelmetControls.VisualId),
            [ModelConstants.GameWatchLion] = new(LionSettings.OptionsGroup, LionControls.Prepare,
                LionControls.Definitions, LionControls.TabName, LionControls.VisualId),
            [ModelConstants.GameWatchVermin] = new(VerminSettings.OptionsGroup, VerminControls.Prepare,
                VerminControls.Definitions, VerminControls.TabName, VerminControls.VisualId),
            [ModelConstants.GameWatchFire] = new(FireSettings.OptionsGroup, FireControls.Prepare,
                FireControls.Definitions, FireControls.TabName, FireControls.VisualId),
            [ModelConstants.GameWatchJudge] = new(JudgeSettings.OptionsGroup, JudgeControls.Prepare,
                JudgeControls.Definitions, JudgeControls.TabName, JudgeControls.VisualId),
            [ModelConstants.GameWatchFlagman] = new(FlagmanSettings.OptionsGroup, FlagmanControls.Prepare,
                FlagmanControls.Definitions, FlagmanControls.TabName, FlagmanControls.VisualId),
            [ModelConstants.ComputerTvGame] = new(ComputerSettings.OptionsGroup, ComputerControls.Prepare,
                ComputerControls.Definitions, ComputerControls.TabName, ComputerControls.VisualId),
            [ModelConstants.ColorTvGameBlockKuzushi] = new(BlockSettings.OptionsGroup, BlockControls.Prepare,
                BlockControls.Definitions, BlockControls.TabName, BlockControls.VisualId),
            [ModelConstants.ColorTvGameRacing112] = new(Racing112Settings.OptionsGroup, Racing112Controls.Prepare,
                Racing112Controls.Definitions, Racing112Controls.TabName, Racing112Controls.VisualId),
            [ModelConstants.ColorTvGame6] = new(ColorTvGame6Settings.OptionsGroup, ColorTvGame6Controls.Prepare,
                ColorTvGame6Controls.Definitions, ColorTvGame6Controls.TabName, ColorTvGame6Controls.VisualId),
            [ModelConstants.ColorTvGame15] = new(ColorTvGame15Settings.OptionsGroup, ColorTvGame15Controls.Prepare,
                ColorTvGame15Controls.Definitions, ColorTvGame15Controls.TabName, ColorTvGame15Controls.VisualId),
        };
}
