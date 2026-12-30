using PinballInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Pinball.Constants.PinballConstants;
using SafebusterInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Safebuster.Constants.SafebusterConstants;
using SquishInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Squish.Constants.SquishConstants;
using MarioBrosInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.MarioBros.Constants.MarioBrosConstants;
using RainShowerInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.RainShower.Constants.RainShowerConstants;
using DonkeyKongJrInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.DonkeyKongJr.Constants.DonkeyKongJrConstants;
using MariosCementFactoryInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.MariosCementFactory.Constants.MariosCementFactoryConstants;
using TropicalFishInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.TropicalFish.Constants.TropicalFishConstants;
using ManholeNewWideScreenInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.NewWideScreen.Manhole.Constants.ManholeConstants;
using LifeboatInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenHorizontal.Lifeboat.Constants.LifeboatConstants;
using BombSweeperInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BombSweeper.Constants.BombSweeperConstants;
using GoldCliffInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.GoldCliff.Constants.GoldCliffConstants;
using ZeldaInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.Zelda.Constants.ZeldaConstants;
using BlackJackInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.GameAndWatch.Boards.MultiScreenVertical.BlackJack.Constants.BlackJackConstants;
using ComputerInputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameInputConstants;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Functions;

internal static partial class InputSettingsFunctions
{
    private static IReadOnlyList<PeripheralControlBinding>
        CreateNintendo64PeripheralControlBindings()
    {
        return
        [
            new(
                PeripheralControlIds.A,
                InputSettingsFunctionsConstants.Nintendo64A),

            new(
                PeripheralControlIds.B,
                InputSettingsFunctionsConstants.Nintendo64B),

            new(
                PeripheralControlIds.CUp,
                InputSettingsFunctionsConstants.Nintendo64CUp),

            new(
                PeripheralControlIds.CDown,
                InputSettingsFunctionsConstants.Nintendo64CDown),

            new(
                PeripheralControlIds.CLeft,
                InputSettingsFunctionsConstants.Nintendo64CLeft),

            new(
                PeripheralControlIds.CRight,
                InputSettingsFunctionsConstants.Nintendo64CRight),

            new(
                PeripheralControlIds.LeftShoulder,
                EmulationControllerCommandIds.L),

            new(
                PeripheralControlIds.RightShoulder,
                EmulationControllerCommandIds.R),

            new(
                PeripheralControlIds.Z,
                EmulationControllerCommandIds.L2),

            new(
                PeripheralControlIds.Start,
                EmulationControllerCommandIds.Start),

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Up)
            {
                PositionId = PeripheralControlIds.Up
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Down)
            {
                PositionId = PeripheralControlIds.Down
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Left)
            {
                PositionId = PeripheralControlIds.Left
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Right)
            {
                PositionId = PeripheralControlIds.Right
            },

            new(
                PeripheralControlIds.LeftStickX,
                InputSettingsFunctionsConstants.Nintendo64StickLeft)
            {
                PositionId = PeripheralControlIds.Left
            },

            new(
                PeripheralControlIds.LeftStickX,
                InputSettingsFunctionsConstants.Nintendo64StickRight)
            {
                PositionId = PeripheralControlIds.Right
            },

            new(
                PeripheralControlIds.LeftStickY,
                InputSettingsFunctionsConstants.Nintendo64StickDown)
            {
                PositionId = PeripheralControlIds.Down
            },

            new(
                PeripheralControlIds.LeftStickY,
                InputSettingsFunctionsConstants.Nintendo64StickUp)
            {
                PositionId = PeripheralControlIds.Up
            }
        ];
    }

    private static IReadOnlyList<PeripheralControlBinding>
        CreateGameCubePeripheralControlBindings()
    {
        return
        [
            new(
                PeripheralControlIds.A,
                EmulationControllerCommandIds.B),

            new(
                PeripheralControlIds.B,
                EmulationControllerCommandIds.Y),

            new(
                PeripheralControlIds.X,
                EmulationControllerCommandIds.A),

            new(
                PeripheralControlIds.Y,
                EmulationControllerCommandIds.X),

            new(
                PeripheralControlIds.Z,
                InputSettingsFunctionsConstants.GameCubeZ),

            new(
                PeripheralControlIds.Start,
                EmulationControllerCommandIds.Start),

            new(
                PeripheralControlIds.LeftTrigger,
                InputSettingsFunctionsConstants.GameCubeL),

            new(
                PeripheralControlIds.RightTrigger,
                InputSettingsFunctionsConstants.GameCubeR),

            new(
                PeripheralControlIds.LeftTrigger,
                InputSettingsFunctionsConstants.GameCubeLHalf)
            {
                Scale = InputSettingsFunctionsConstants.GameCubeHalfPressureScale
            },

            new(
                PeripheralControlIds.RightTrigger,
                InputSettingsFunctionsConstants.GameCubeRHalf)
            {
                Scale = InputSettingsFunctionsConstants.GameCubeHalfPressureScale
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Up)
            {
                PositionId = PeripheralControlIds.Up
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Down)
            {
                PositionId = PeripheralControlIds.Down
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Left)
            {
                PositionId = PeripheralControlIds.Left
            },

            new(
                PeripheralControlIds.DirectionalPad,
                EmulationControllerCommandIds.Right)
            {
                PositionId = PeripheralControlIds.Right
            },

            new(
                PeripheralControlIds.LeftStickX,
                InputSettingsFunctionsConstants.GameCubeStickLeft)
            {
                PositionId = PeripheralControlIds.Left
            },

            new(
                PeripheralControlIds.LeftStickX,
                InputSettingsFunctionsConstants.GameCubeStickRight)
            {
                PositionId = PeripheralControlIds.Right
            },

            new(
                PeripheralControlIds.LeftStickY,
                InputSettingsFunctionsConstants.GameCubeStickUp)
            {
                PositionId = PeripheralControlIds.Up
            },

            new(
                PeripheralControlIds.LeftStickY,
                InputSettingsFunctionsConstants.GameCubeStickDown)
            {
                PositionId = PeripheralControlIds.Down
            },

            new(
                PeripheralControlIds.RightStickX,
                InputSettingsFunctionsConstants.GameCubeCLeft)
            {
                PositionId = PeripheralControlIds.Left
            },

            new(
                PeripheralControlIds.RightStickX,
                InputSettingsFunctionsConstants.GameCubeCRight)
            {
                PositionId = PeripheralControlIds.Right
            },

            new(
                PeripheralControlIds.RightStickY,
                InputSettingsFunctionsConstants.GameCubeCUp)
            {
                PositionId = PeripheralControlIds.Up
            },

            new(
                PeripheralControlIds.RightStickY,
                InputSettingsFunctionsConstants.GameCubeCDown)
            {
                PositionId = PeripheralControlIds.Down
            }
        ];
    }

    private static IReadOnlyDictionary<
        string,
        IReadOnlyList<PeripheralControlBinding>>
            BuildPeripheralControlBindings(
                PeripheralCategory type,
                Model model)
    {
        var bindings = new Dictionary<
            string,
            IReadOnlyList<PeripheralControlBinding>>(
                StringComparer.Ordinal);

        if (type != PeripheralCategory.Joystick)
            return bindings;

        switch (model.Id)
        {
            case ModelConstants.GameWatchFlagman:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFlagmanControls, [new(PeripheralControlIds.A, "Number1"), new(PeripheralControlIds.B, "Number2"), new(PeripheralControlIds.X, "Number3"), new(PeripheralControlIds.Y, "Number4")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFlagmanOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset")]);
                break;
            case ModelConstants.GameWatchBall:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchBallControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchBallOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset")]);
                break;
            case ModelConstants.GameWatchManhole:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchManholeControls, [new(PeripheralControlIds.A, "LeftUp"), new(PeripheralControlIds.B, "RightUp"), new(PeripheralControlIds.X, "LeftDown"), new(PeripheralControlIds.Y, "RightDown")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchManholeOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchChef:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchChefControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchChefOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchEgg:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchEggControls, [new(PeripheralControlIds.A, "LeftUp"), new(PeripheralControlIds.B, "RightUp"), new(PeripheralControlIds.X, "LeftDown"), new(PeripheralControlIds.Y, "RightDown")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchEggOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchFireWideScreen:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFireWideScreenControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFireWideScreenOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchFireAttack:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFireAttackControls, [new(PeripheralControlIds.A, "LeftUp"), new(PeripheralControlIds.B, "RightUp"), new(PeripheralControlIds.X, "LeftDown"), new(PeripheralControlIds.Y, "RightDown")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFireAttackOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchMickeyMouse:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchMickeyMouseControls, [new(PeripheralControlIds.A, "LeftUp"), new(PeripheralControlIds.B, "RightUp"), new(PeripheralControlIds.X, "LeftDown"), new(PeripheralControlIds.Y, "RightDown")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchMickeyMouseOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchOctopus:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchOctopusControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchOctopusOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchMickeyAndDonald:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchMickeyAndDonaldControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right"), new(PeripheralControlIds.Up, "Up"), new(PeripheralControlIds.Down, "Down")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchMickeyAndDonaldOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchGreenHouse:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchGreenHouseControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right"), new(PeripheralControlIds.Up, "Up"), new(PeripheralControlIds.Down, "Down"), new(PeripheralControlIds.A, "Spray")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchGreenHouseOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchDonkeyKongII:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongIIControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right"), new(PeripheralControlIds.Up, "Up"), new(PeripheralControlIds.Down, "Down"), new(PeripheralControlIds.A, "Jump")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongIIOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchPinball:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchPinballControls, [new(PeripheralControlIds.Left, PinballInputs.Left), new(PeripheralControlIds.Right, PinballInputs.Right)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchPinballOptions, [new(PeripheralControlIds.Select, PinballInputs.Time), new(PeripheralControlIds.A, PinballInputs.GameA), new(PeripheralControlIds.B, PinballInputs.GameB), new(PeripheralControlIds.Mode, PinballInputs.Reset), new(PeripheralControlIds.X, PinballInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchSafebuster:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchSafebusterControls, [new(PeripheralControlIds.Left, SafebusterInputs.Left), new(PeripheralControlIds.Right, SafebusterInputs.Right)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchSafebusterOptions, [new(PeripheralControlIds.Select, SafebusterInputs.Time), new(PeripheralControlIds.A, SafebusterInputs.GameA), new(PeripheralControlIds.B, SafebusterInputs.GameB), new(PeripheralControlIds.Mode, SafebusterInputs.Reset), new(PeripheralControlIds.X, SafebusterInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchSquish:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchSquishControls, [new(PeripheralControlIds.Left, SquishInputs.Left), new(PeripheralControlIds.Right, SquishInputs.Right), new(PeripheralControlIds.Up, SquishInputs.Up), new(PeripheralControlIds.Down, SquishInputs.Down)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchSquishOptions, [new(PeripheralControlIds.Select, SquishInputs.Time), new(PeripheralControlIds.A, SquishInputs.GameA), new(PeripheralControlIds.B, SquishInputs.GameB), new(PeripheralControlIds.Mode, SquishInputs.Reset), new(PeripheralControlIds.X, SquishInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchMarioBros:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchMarioBrosControls, [new(PeripheralControlIds.Up, MarioBrosInputs.LeftUp), new(PeripheralControlIds.Down, MarioBrosInputs.LeftDown), new(PeripheralControlIds.A, MarioBrosInputs.RightUp), new(PeripheralControlIds.B, MarioBrosInputs.RightDown)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchMarioBrosOptions, [new(PeripheralControlIds.Select, MarioBrosInputs.Time), new(PeripheralControlIds.A, MarioBrosInputs.GameA), new(PeripheralControlIds.B, MarioBrosInputs.GameB), new(PeripheralControlIds.Mode, MarioBrosInputs.Reset), new(PeripheralControlIds.X, MarioBrosInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchRainShower:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchRainShowerControls, [new(PeripheralControlIds.Left, RainShowerInputs.Left), new(PeripheralControlIds.Right, RainShowerInputs.Right), new(PeripheralControlIds.Up, RainShowerInputs.Up), new(PeripheralControlIds.Down, RainShowerInputs.Down), new(PeripheralControlIds.A, RainShowerInputs.Move)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchRainShowerOptions, [new(PeripheralControlIds.Select, RainShowerInputs.Time), new(PeripheralControlIds.A, RainShowerInputs.GameA), new(PeripheralControlIds.B, RainShowerInputs.GameB), new(PeripheralControlIds.Mode, RainShowerInputs.Reset), new(PeripheralControlIds.X, RainShowerInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchDonkeyKongJr:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongJrControls, [new(PeripheralControlIds.Left, DonkeyKongJrInputs.Left), new(PeripheralControlIds.Right, DonkeyKongJrInputs.Right), new(PeripheralControlIds.Up, DonkeyKongJrInputs.Up), new(PeripheralControlIds.Down, DonkeyKongJrInputs.Down), new(PeripheralControlIds.A, DonkeyKongJrInputs.Jump)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongJrOptions, [new(PeripheralControlIds.Select, DonkeyKongJrInputs.Time), new(PeripheralControlIds.A, DonkeyKongJrInputs.GameA), new(PeripheralControlIds.B, DonkeyKongJrInputs.GameB), new(PeripheralControlIds.Mode, DonkeyKongJrInputs.Reset), new(PeripheralControlIds.X, DonkeyKongJrInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchMariosCementFactory:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchMariosCementFactoryControls, [new(PeripheralControlIds.Left, MariosCementFactoryInputs.Left), new(PeripheralControlIds.Right, MariosCementFactoryInputs.Right), new(PeripheralControlIds.A, MariosCementFactoryInputs.Open)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchMariosCementFactoryOptions, [new(PeripheralControlIds.Select, MariosCementFactoryInputs.Time), new(PeripheralControlIds.A, MariosCementFactoryInputs.GameA), new(PeripheralControlIds.B, MariosCementFactoryInputs.GameB), new(PeripheralControlIds.Mode, MariosCementFactoryInputs.Reset), new(PeripheralControlIds.X, MariosCementFactoryInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchTropicalFish:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchTropicalFishControls, [new(PeripheralControlIds.Left, TropicalFishInputs.Left), new(PeripheralControlIds.Right, TropicalFishInputs.Right)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchTropicalFishOptions, [new(PeripheralControlIds.Select, TropicalFishInputs.Time), new(PeripheralControlIds.A, TropicalFishInputs.GameA), new(PeripheralControlIds.B, TropicalFishInputs.GameB), new(PeripheralControlIds.Mode, TropicalFishInputs.Reset), new(PeripheralControlIds.X, TropicalFishInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchManholeNewWideScreen:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchManholeNewWideScreenControls, [new(PeripheralControlIds.A, ManholeNewWideScreenInputs.LeftUp), new(PeripheralControlIds.B, ManholeNewWideScreenInputs.RightUp), new(PeripheralControlIds.X, ManholeNewWideScreenInputs.LeftDown), new(PeripheralControlIds.Y, ManholeNewWideScreenInputs.RightDown)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchManholeNewWideScreenOptions, [new(PeripheralControlIds.Select, ManholeNewWideScreenInputs.Time), new(PeripheralControlIds.A, ManholeNewWideScreenInputs.GameA), new(PeripheralControlIds.B, ManholeNewWideScreenInputs.GameB), new(PeripheralControlIds.Mode, ManholeNewWideScreenInputs.Reset), new(PeripheralControlIds.X, ManholeNewWideScreenInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchLifeboat:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchLifeboatControls, [new(PeripheralControlIds.Left, LifeboatInputs.Left), new(PeripheralControlIds.Right, LifeboatInputs.Right)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchLifeboatOptions, [new(PeripheralControlIds.Select, LifeboatInputs.Time), new(PeripheralControlIds.A, LifeboatInputs.GameA), new(PeripheralControlIds.B, LifeboatInputs.GameB), new(PeripheralControlIds.Mode, LifeboatInputs.Reset), new(PeripheralControlIds.X, LifeboatInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchBombSweeper:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchBombSweeperControls, [new(PeripheralControlIds.Left, BombSweeperInputs.Left), new(PeripheralControlIds.Right, BombSweeperInputs.Right), new(PeripheralControlIds.Up, BombSweeperInputs.Up), new(PeripheralControlIds.Down, BombSweeperInputs.Down)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchBombSweeperOptions, [new(PeripheralControlIds.Select, BombSweeperInputs.Time), new(PeripheralControlIds.A, BombSweeperInputs.GameA), new(PeripheralControlIds.B, BombSweeperInputs.GameB), new(PeripheralControlIds.Mode, BombSweeperInputs.Reset), new(PeripheralControlIds.X, BombSweeperInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchGoldCliff:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchGoldCliffControls, [new(PeripheralControlIds.Left, GoldCliffInputs.Left), new(PeripheralControlIds.Right, GoldCliffInputs.Right), new(PeripheralControlIds.Up, GoldCliffInputs.Up), new(PeripheralControlIds.Down, GoldCliffInputs.Down), new(PeripheralControlIds.A, GoldCliffInputs.Jump)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchGoldCliffOptions, [new(PeripheralControlIds.Select, GoldCliffInputs.Time), new(PeripheralControlIds.A, GoldCliffInputs.Game), new(PeripheralControlIds.B, GoldCliffInputs.Continue), new(PeripheralControlIds.Mode, GoldCliffInputs.Reset), new(PeripheralControlIds.X, GoldCliffInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchZelda:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchZeldaControls, [new(PeripheralControlIds.Left, ZeldaInputs.Left), new(PeripheralControlIds.Right, ZeldaInputs.Right), new(PeripheralControlIds.Up, ZeldaInputs.Up), new(PeripheralControlIds.Down, ZeldaInputs.Down), new(PeripheralControlIds.A, ZeldaInputs.Attack)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchZeldaOptions, [new(PeripheralControlIds.Select, ZeldaInputs.Time), new(PeripheralControlIds.A, ZeldaInputs.Game), new(PeripheralControlIds.B, ZeldaInputs.Continue), new(PeripheralControlIds.Mode, ZeldaInputs.Reset), new(PeripheralControlIds.X, ZeldaInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchBlackJack:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchBlackJackControls, [new(PeripheralControlIds.A, BlackJackInputs.DoubleDown), new(PeripheralControlIds.B, BlackJackInputs.Hit), new(PeripheralControlIds.X, BlackJackInputs.Stand), new(PeripheralControlIds.Y, BlackJackInputs.Enter)]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchBlackJackOptions, [new(PeripheralControlIds.Select, BlackJackInputs.Time), new(PeripheralControlIds.A, BlackJackInputs.GameA), new(PeripheralControlIds.B, BlackJackInputs.GameB), new(PeripheralControlIds.Mode, BlackJackInputs.Reset), new(PeripheralControlIds.X, BlackJackInputs.Alarm)]);
                break;
            case ModelConstants.GameWatchDonkeyKong:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right"), new(PeripheralControlIds.Up, "Up"), new(PeripheralControlIds.Down, "Down"), new(PeripheralControlIds.A, "Jump")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchDonkeyKongOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchOilPanic:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchOilPanicControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchOilPanicOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchParachute:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchParachuteControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchParachuteOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchPopeye:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchPopeyeControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchPopeyeOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchSnoopyTennis:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchSnoopyTennisControls, [new(PeripheralControlIds.Up, "Up"), new(PeripheralControlIds.Down, "Down"), new(PeripheralControlIds.A, "Hit")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchSnoopyTennisOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchTurtleBridge:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchTurtleBridgeControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchTurtleBridgeOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchHelmet:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchHelmetControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchHelmetOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchLion:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchLionControls, [new(PeripheralControlIds.A, "LeftUp"), new(PeripheralControlIds.B, "LeftDown"), new(PeripheralControlIds.X, "RightUp"), new(PeripheralControlIds.Y, "RightDown")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchLionOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset"), new(PeripheralControlIds.X, "Alarm")]);
                break;
            case ModelConstants.GameWatchVermin:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchVerminControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchVerminOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset")]);
                break;
            case ModelConstants.GameWatchFire:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFireControls, [new(PeripheralControlIds.Left, "Left"), new(PeripheralControlIds.Right, "Right")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchFireOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset")]);
                break;
            case ModelConstants.GameWatchJudge:
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchJudgeControls, [new(PeripheralControlIds.A, "Hit"), new(PeripheralControlIds.B, "Dodge")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchJudgeOptions, [new(PeripheralControlIds.Select, "Time"), new(PeripheralControlIds.A, "GameA"), new(PeripheralControlIds.B, "GameB"), new(PeripheralControlIds.Mode, "Reset")]);
                bindings.Add(PeripheralHardwareIds.NintendoGameWatchJudgeSecondControls, [new(PeripheralControlIds.A, "Hit"), new(PeripheralControlIds.B, "Dodge")]);
                break;
            case ModelConstants.ComputerTvGame:
                IReadOnlyList<PeripheralControlBinding> computerControls =
                [
                    new(PeripheralControlIds.Down, ComputerInputs.Down),
                    new(PeripheralControlIds.Right, ComputerInputs.Right),
                    new(PeripheralControlIds.A, ComputerInputs.Place),
                    new(PeripheralControlIds.B, ComputerInputs.Pass)
                ];
                bindings.Add(PeripheralHardwareIds.NintendoComputerTvGameLeft, computerControls);
                bindings.Add(PeripheralHardwareIds.NintendoComputerTvGameRight, computerControls);
                break;
            case ModelConstants.ColorTvGameBlockKuzushi:
                bindings.Add(PeripheralHardwareIds.NintendoBlockKuzushiControls,
                [
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Up) { PositionId = PeripheralControlIds.Up },
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Down) { PositionId = PeripheralControlIds.Down },
                    new(PeripheralControlIds.A, RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi.Constants.BlockKuzushiInputConstants.Serve)
                ]);
                break;
            case ModelConstants.ColorTvGameRacing112:
                IReadOnlyList<PeripheralControlBinding> racingSteering =
                [
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Up) { PositionId = PeripheralControlIds.Up },
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Down) { PositionId = PeripheralControlIds.Down }
                ];
                bindings.Add(PeripheralHardwareIds.NintendoRacing112Wheel,
                    [.. racingSteering, new(PeripheralControlIds.GearShift,
                        RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Constants.Racing112InputConstants.Gear)]);
                bindings.Add(PeripheralHardwareIds.NintendoRacing112Paddle, racingSteering);
                break;
            case ModelConstants.ColorTvGame6:
            case ModelConstants.ColorTvGame15:
                IReadOnlyList<PeripheralControlBinding> paddle =
                [
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Up) { PositionId = PeripheralControlIds.Up },
                    new(PeripheralControlIds.Steering, EmulationControllerCommandIds.Down) { PositionId = PeripheralControlIds.Down }
                ];
                bindings.Add(model.Id == ModelConstants.ColorTvGame15 ? PeripheralHardwareIds.NintendoColorTvGame15Controls : PeripheralHardwareIds.NintendoColorTvGame6Controls, paddle);
                bindings.Add(model.Id == ModelConstants.ColorTvGame15 ? PeripheralHardwareIds.NintendoColorTvGame15RightControls : PeripheralHardwareIds.NintendoColorTvGame6RightControls, paddle);
                break;
            case ModelConstants.Nintendo64:

                bindings.Add(
                    PeripheralHardwareIds.Nintendo64Pad,
                    CreateNintendo64PeripheralControlBindings());

                break;

            case ModelConstants.GameCube:

                var gameCubeBindings =
                    CreateGameCubePeripheralControlBindings();

                bindings.Add(
                    PeripheralHardwareIds.NintendoGameCubePad,
                    gameCubeBindings);

                bindings.Add(
                    PeripheralHardwareIds.NintendoGameCubeWaveBird,
                    gameCubeBindings);

                break;
        }

        return bindings;
    }
}
