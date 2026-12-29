using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Functions;
using System.Globalization;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants;
using Inputs = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameInputConstants;
using Settings = RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Constants.ComputerTvGameConfigurationConstants;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ComputerTvGame.Functions;

internal static class ComputerTvGameInputFunctions
{
    internal static IReadOnlyList<InputBindingDefinition> Definitions(int port) => port == Settings.OptionsGroup
        ? [Definition(Inputs.ModeA, "Keyboard:F1"), Definition(Inputs.ModeB, "Keyboard:F2"),
            Definition(Inputs.ModeC, "Keyboard:F3"), Definition(Inputs.ModeD, "Keyboard:F4"),
            Definition(Inputs.Reset, "Keyboard:F5"), Definition(Inputs.Judge, "Keyboard:F6")]
        : [Definition(Inputs.Down, port == 0 ? "Keyboard:Down" : "Keyboard:S"),
            Definition(Inputs.Right, port == 0 ? "Keyboard:Right" : "Keyboard:D"),
            Definition(Inputs.Pass, port == 0 ? "Keyboard:RightShift" : "Keyboard:LeftShift"),
            Definition(Inputs.Place, port == 0 ? "Keyboard:Return" : "Keyboard:Space")];

    private static InputBindingDefinition Definition(string command, string binding) =>
        new(command, NintendoEmuResourceFunctions.ForMachine(Settings.ResourcePrefix, command), binding);

    internal static MachineConfiguration Prepare(MachineConfiguration configuration)
    {
        var input = configuration.Input ?? new InputConfiguration();
        var controllers = (input.Controllers ?? []).ToList();
        for (var port = 0; port < Settings.InputGroupCount; port++)
            if (!controllers.Any(binding => binding.Port == port))
                controllers.Add(new(port, PeripheralCategory.Joystick,
                    Mappings: Definitions(port).ToDictionary(definition => definition.Id, definition => definition.DefaultBinding),
                    VisualId: VisualId(port)));
        return configuration with { Input = input with { Controllers = controllers } };
    }

    internal static EmulationInputSnapshot Map(EmulationInputSnapshot snapshot, MachineConfiguration configuration)
    {
        var bindings = Prepare(configuration).Input!.Controllers!;
        var controllers = new EmulationControllerState[Settings.InputGroupCount];
        for (var port = 0; port < controllers.Length; port++)
        {
            var binding = bindings.First(item => item.Port == port);
            uint buttons = 0;
            if (binding.Peripheral != PeripheralCategory.None)
            {
                var source = EmulationSdk.InputProcessing.ResolveController(binding.DeviceId, snapshot.Controllers, port);
                var indices = port == Settings.OptionsGroup ? Inputs.PanelButtons : Inputs.PlayerButtons;
                foreach (var mapping in binding.Mappings ?? new Dictionary<string, string>())
                    if (indices.TryGetValue(mapping.Key, out var bit) && !string.IsNullOrWhiteSpace(mapping.Value)
                        && EmulationSdk.InputProcessing.InputSourcePressure(mapping.Value, source, snapshot) > .5f)
                        // Le panneau gauche domestique est raccordé à l'entrée SET bit 3,
                        // le panneau droit à SET bit 4 (désignations P2/P1 du pilote arcade).
                        buttons |= 1u << (mapping.Key == Inputs.Place ? port == 0 ? 3 : 4 : bit);
            }
            controllers[port] = EmulationControllerState.Empty with { Buttons = buttons };
        }
        return snapshot with { Controllers = controllers };
    }

    internal static string VisualId(int port) => port == Settings.OptionsGroup ? Inputs.OptionsVisual : port == 0 ? Inputs.LeftVisual : Inputs.RightVisual;
    private static readonly IEmulationModuleLocalization Localization = CoreHostFunctions.CreateLocalization(
        typeof(ComputerTvGameInputFunctions).Assembly, "RetroMediaLab.Emulation.Nintendo.Resources.Emulation");
    internal static string TabName(int port)
    {
        var key = NintendoEmuResourceFunctions.ForMachine(Settings.ResourcePrefix, (port == Settings.OptionsGroup ? "Options" : port == 0 ? "Pad1" : "Pad2"));
        return Localization.TryGetString(key, CultureInfo.CurrentUICulture, out var value) ? value : key;
    }
}
