using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
using RetroMediaLab.App.Constants.Input.Bindings;
using RetroMediaLab.App.Constants.Input.Emulation.Windows;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Services.Input.Bindings;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;

namespace RetroMediaLab.App.Functions.Input.Bindings;

internal static class EmulationPeripheralAxisChoicesFunctions
{
    internal sealed record AxisChoice(
        string Label,
        string? Binding,
        string? DeviceId = null);

    internal static IReadOnlyList<AxisChoice> ReadChoices(
        IGameInputControllerSource controllerSource,
        EmulationPeripheralAxisDefinition definition,
        EmulationPeripheralPointerSettings? pointerSettings,
        string? currentBinding)
    {
        controllerSource.StartMonitoring();

        var choices = new List<AxisChoice>
        {
            new(
                LocExtension.Get(
                    EmulationPeripheralAxisChoicesConstants.RestoreDefault),
                null),

            new(
                LocExtension.Get(EmulationPeripheralAxisChoicesConstants.None),
                string.Empty)
        };

        if (pointerSettings is not null
            && definition.Mode != EmulationInputAxisMode.Analog)
        {
            choices.Add(new(
                LocExtension.Get(
                    EmulationPeripheralAxisChoicesConstants.SystemX),
                EmulationPeripheralAxisChoicesConstants.PointerX));

            choices.Add(new(
                LocExtension.Get(
                    EmulationPeripheralAxisChoicesConstants.SystemY),
                EmulationPeripheralAxisChoicesConstants.PointerY));
        }

        var devices =
            controllerSource.GetConnectedDevices();

        foreach (var device in devices)
        {
            var productName =
                ControllerVisualProfileStore.TryGet(
                    device.Id,
                    out var profile)
                ? ControllerVisualProfileStore.DisplayName(
                    profile.Model,
                    profile.DisplayName)
                : device.ProductName;

            foreach (var axis in device.Controls
                .Where(control =>
                    control.Type == GameInputControlType.Axis)
                .OrderBy(control => control.Index))
            {
                var binding = InputBindingSyntax.Controller(
                    device.Id,
                    GameInputEmulationMappingConstants.AxisControlPrefix + axis.Index);

                if (choices.Any(choice => string.Equals(
                    choice.Binding,
                    binding,
                    StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                var axisName = string.Format(
                    LocExtension.Get(
                        EmulationPeripheralAxisChoicesConstants.AxisLabel),
                    axis.Index);

                if (axis.Label != GameInputLabel.None)
                {
                    axisName += EmulationPeripheralAxisChoicesConstants.Separator + axis.Label;
                }

                choices.Add(new AxisChoice(
                    productName + EmulationPeripheralAxisChoicesConstants.Separator + axisName,
                    binding,
                    device.Id));
            }
        }

        if (!string.IsNullOrEmpty(currentBinding)
            && !choices.Any(choice => string.Equals(
                choice.Binding,
                currentBinding,
                StringComparison.OrdinalIgnoreCase)))
        {
            var deviceId =
                EmulationSdk.InputProcessing
                    .ParseControllerDeviceId(currentBinding);

            var productName = deviceId is null
                ? null
                : ControllerBindingNames.Find(deviceId);

            var savedLabel = LocExtension.Get(
                EmulationPeripheralAxisChoicesConstants.Saved);

            choices.Add(new AxisChoice(
                string.IsNullOrWhiteSpace(productName)
                    ? savedLabel + EmulationPeripheralAxisChoicesConstants.Separator + currentBinding
                    : productName + EmulationPeripheralAxisChoicesConstants.Separator + currentBinding,
                currentBinding,
                deviceId));
        }

        return choices.AsReadOnly();
    }
}
