using ManholeSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole.Constants.ManholeConstants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Manhole.Functions;
using HelmetSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet.Constants.HelmetConstants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Helmet.Functions;
using LionSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Constants.LionConstants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Gold.Lion.Functions;
using VerminSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Constants.VerminConstants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Vermin.Functions;
using FireSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Constants.FireConstants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Fire.Functions;
using JudgeSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Constants.JudgeConstants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Judge.Functions;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Functions;
using FlagmanSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Flagman.Constants.FlagmanConstants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Functions;
using BallSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.Silver.Ball.Constants.BallConstants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Functions;
using ComputerSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameConfigurationConstants;
using ComputerBoardConstants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameBoardConstants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Functions;
using BlockSettings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiConfigurationConstants;
using MitsubishiBlockChip = RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Services.M58821P;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Functions;
using Racing112Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112ConfigurationConstants;
using MitsubishiRacingChip = RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Services.M58820P;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Interfaces;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Contracts;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Functions;
using ColorTvGame6Constants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame6.Constants.ColorTvGame6ConfigurationConstants;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Functions;
using ColorTvGame15Constants = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Constants.ColorTvGame15ConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Dictionaries;

/// <summary>Sélectionne l'assemblage de chaque machine prise en charge par NintendoEmu.</summary>
internal static class ModelCatalog
{
    internal static IReadOnlyDictionary<string, NintendoEmuModelDefinition> All { get; } =
        new Dictionary<string, NintendoEmuModelDefinition>(StringComparer.Ordinal)
        {
            [BallSettings.Model] = new(BallSettings.Model, BallSettings.FrameRate, BallSettings.SampleRate,
                false, BallSettings.InputGroups, BallConfiguration.Defaults, BallConfiguration.DescribeSettings,
                BallConfiguration.Summarize, BallConfiguration.Validate, BallInputFunctions.Prepare, BallInputFunctions.Map,
                BallConfiguration.Create, BallConfiguration.FirmwareSlots, BallConfiguration.ScanFileAsync),
            [ManholeSettings.Model] = new(ManholeSettings.Model, ManholeSettings.FrameRate, ManholeSettings.SampleRate,
                false, ManholeSettings.InputGroups, ManholeConfiguration.Defaults, ManholeConfiguration.DescribeSettings,
                ManholeConfiguration.Summarize, ManholeConfiguration.Validate, ManholeInputFunctions.Prepare, ManholeInputFunctions.Map,
                ManholeConfiguration.Create, ManholeConfiguration.FirmwareSlots, ManholeConfiguration.ScanFileAsync),
            [HelmetSettings.Model] = new(HelmetSettings.Model, HelmetSettings.FrameRate, HelmetSettings.SampleRate,
                false, HelmetSettings.InputGroups, HelmetConfiguration.Defaults, HelmetConfiguration.DescribeSettings,
                HelmetConfiguration.Summarize, HelmetConfiguration.Validate, HelmetInputFunctions.Prepare, HelmetInputFunctions.Map,
                HelmetConfiguration.Create, HelmetConfiguration.FirmwareSlots, HelmetConfiguration.ScanFileAsync),
            [LionSettings.Model] = new(LionSettings.Model, LionSettings.FrameRate, LionSettings.SampleRate,
                false, LionSettings.InputGroups, LionConfiguration.Defaults, LionConfiguration.DescribeSettings,
                LionConfiguration.Summarize, LionConfiguration.Validate, LionInputFunctions.Prepare, LionInputFunctions.Map,
                LionConfiguration.Create, LionConfiguration.FirmwareSlots, LionConfiguration.ScanFileAsync),
            [VerminSettings.Model] = new(VerminSettings.Model, VerminSettings.FrameRate, VerminSettings.SampleRate,
                false, VerminSettings.InputGroups, VerminConfiguration.Defaults, VerminConfiguration.DescribeSettings,
                VerminConfiguration.Summarize, VerminConfiguration.Validate, VerminInputFunctions.Prepare, VerminInputFunctions.Map,
                VerminConfiguration.Create, VerminConfiguration.FirmwareSlots, VerminConfiguration.ScanFileAsync),
            [FireSettings.Model] = new(FireSettings.Model, FireSettings.FrameRate, FireSettings.SampleRate,
                false, FireSettings.InputGroups, FireConfiguration.Defaults, FireConfiguration.DescribeSettings,
                FireConfiguration.Summarize, FireConfiguration.Validate, FireInputFunctions.Prepare, FireInputFunctions.Map,
                FireConfiguration.Create, FireConfiguration.FirmwareSlots, FireConfiguration.ScanFileAsync),
            [JudgeSettings.Model] = new(JudgeSettings.Model, JudgeSettings.FrameRate, JudgeSettings.SampleRate,
                false, JudgeSettings.InputGroups, JudgeConfiguration.Defaults, JudgeConfiguration.DescribeSettings,
                JudgeConfiguration.Summarize, JudgeConfiguration.Validate, JudgeInputFunctions.Prepare, JudgeInputFunctions.Map,
                JudgeConfiguration.Create, JudgeConfiguration.FirmwareSlots, JudgeConfiguration.ScanFileAsync),
            [FlagmanSettings.Model] = new(FlagmanSettings.Model, FlagmanSettings.FrameRate, FlagmanSettings.SampleRate,
                false, FlagmanSettings.InputGroups, FlagmanConfiguration.Defaults, FlagmanConfiguration.DescribeSettings,
                FlagmanConfiguration.Summarize, FlagmanConfiguration.Validate, FlagmanInputFunctions.Prepare, FlagmanInputFunctions.Map,
                FlagmanConfiguration.Create, FlagmanConfiguration.FirmwareSlots, FlagmanConfiguration.ScanFileAsync),
            [ComputerSettings.Model] = new(ComputerSettings.Model, ComputerBoardConstants.FrameRate,
                ComputerBoardConstants.SampleRate, false, ComputerSettings.InputGroupCount,
                ComputerTvGameConfiguration.Defaults, ComputerTvGameConfiguration.DescribeSettings, ComputerTvGameConfiguration.Summarize,
                ComputerTvGameConfiguration.Validate, ComputerTvGameInputFunctions.Prepare, ComputerTvGameInputFunctions.Map,
                configuration => new ComputerTvGameBoard(ComputerTvGameConfiguration.LoadProgram(configuration)),
                ComputerTvGameConfiguration.FirmwareSlots, ComputerTvGameFirmware.ScanFileAsync),
            [BlockSettings.Model] = new(BlockSettings.Model, MitsubishiBlockChip.NominalFrameRate,
                MitsubishiBlockChip.NominalSampleRate, true, BlockSettings.InputGroupCount,
                BlockKuzushiConfiguration.Defaults, BlockKuzushiConfiguration.DescribeSettings, BlockKuzushiConfiguration.Summarize,
                BlockKuzushiConfiguration.Validate, BlockKuzushiInputFunctions.Prepare, BlockKuzushiInputFunctions.Map,
                configuration => new ColorTvGameBlockKuzushiBoard(configuration.Options)),
            [ColorTvGame15Constants.Model] = new(ColorTvGame15Constants.Model,
                ColorTvGame15Constants.NominalFrameRate, ColorTvGame15Constants.AudioSampleRate, true,
                ColorTvGame15Constants.InputGroupCount,
                ColorTvGame15Configuration.Defaults, ColorTvGame15Configuration.DescribeSettings,
                ColorTvGame15Configuration.Summarize, ColorTvGame15Configuration.Validate,
                ColorTvGame15InputFunctions.Prepare, ColorTvGame15InputFunctions.Map,
                configuration => new ColorTvGame15Board(configuration.Options)),
            [ColorTvGame6Constants.Model] = new(ColorTvGame6Constants.Model,
                ColorTvGame6Constants.NominalFrameRate, ColorTvGame6Constants.AudioSampleRate, true,
                ColorTvGame6Constants.InputGroupCount,
                ColorTvGame6Configuration.Defaults, ColorTvGame6Configuration.DescribeSettings,
                ColorTvGame6Configuration.Summarize, ColorTvGame6Configuration.Validate,
                ColorTvGame6InputFunctions.Prepare, ColorTvGame6InputFunctions.Map,
                configuration => new ColorTvGame6Board(configuration.Options)),
            [Racing112Settings.Model] = new(Racing112Settings.Model, MitsubishiRacingChip.NominalFrameRate,
                MitsubishiRacingChip.NominalSampleRate, true, Racing112Settings.InputGroupCount,
                Racing112Configuration.Defaults, Racing112Configuration.DescribeSettings, Racing112Configuration.Summarize,
                Racing112Configuration.Validate, Racing112InputFunctions.Prepare, Racing112InputFunctions.Map,
                configuration => new ColorTvGameRacing112Board(configuration.Options))
        };

    internal static NintendoEmuModelDefinition Get(string model) => All.TryGetValue(model, out var definition)
        ? definition : throw new ArgumentOutOfRangeException(nameof(model), model, null);
}
