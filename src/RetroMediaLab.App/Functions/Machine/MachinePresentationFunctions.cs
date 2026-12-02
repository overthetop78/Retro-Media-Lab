using RetroMediaLab.VideoPresentation.Windows.Constants.Rendering.Emulation;
using RetroMediaLab.App.Constants.Machine;
using System.Globalization;
using RetroMediaLab.Emulation;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.App.Localization.Extensions;
using RetroMediaLab.App.Contracts.Machine;

namespace RetroMediaLab.App.Functions.Machine;

internal static class MachinePresentationFunctions
{
    internal static bool StatusAboveDisplay(string moduleId, string machineId) =>
        string.Equals(moduleId, MachinePresentationConstants.StatusAboveDisplayModuleId, StringComparison.Ordinal)
        && string.Equals(machineId, MachinePresentationConstants.StatusAboveDisplayMachineId, StringComparison.Ordinal);

    internal static void UpdateStatus(MachineCommandPresentation presentation, VideoFrame frame,
        double expectedFramesPerSecond, double measuredFramesPerSecond, EmulationExecutionRate? executionRate = null,
        long? processorClockHz = null)
    {
        presentation.Status.Text = Status(frame, expectedFramesPerSecond, measuredFramesPerSecond, executionRate);
        presentation.SizeStatus.Text = string.Format(CultureInfo.CurrentCulture, MachinePresentationConstants.SizeStatusFormat, frame.Width, frame.ImageHeight);
        presentation.FpsStatus.Text = string.Format(CultureInfo.CurrentCulture, MachinePresentationConstants.FpsStatusFormat, measuredFramesPerSecond);
        presentation.FrequencyStatus.Text = string.Format(CultureInfo.CurrentCulture, MachinePresentationConstants.FrequencyStatusFormat,
            expectedFramesPerSecond > MachineVideoPresentationConstants.EmptyMeasurement ? expectedFramesPerSecond : measuredFramesPerSecond);
        presentation.ExecutionStatus.Text = ProcessorStatus(executionRate, processorClockHz);
    }

    internal static string ProcessorStatus(EmulationExecutionRate? executionRate, long? processorClockHz) =>
        executionRate?.EffectiveMegahertz is { } megahertz
            ? LocExtension.Get(MachinePresentationConstants.ExecutionRateResourceKey, megahertz,
                executionRate.Value.SpeedRatio * MachinePresentationConstants.PercentScale).Trim(MachinePresentationConstants.StatusSeparator.ToCharArray())
            : processorClockHz is > 0
                ? string.Format(CultureInfo.CurrentCulture, "{0:0.00} MHz", processorClockHz.Value / 1_000_000d)
                : "—";

    internal static string RendererName(EmulationVideoRenderer renderer) => renderer switch
    {
        EmulationVideoRenderer.Direct3D11 => MachinePresentationConstants.Direct3D11Renderer,
        EmulationVideoRenderer.Wpf => MachinePresentationConstants.WpfRenderer,
        _ => renderer.ToString()
    };

    internal static string Status(VideoFrame frame, double expectedFramesPerSecond, double measuredFramesPerSecond, EmulationExecutionRate? executionRate = null)
    {
        var frequency = expectedFramesPerSecond > MachineVideoPresentationConstants.EmptyMeasurement ? expectedFramesPerSecond : measuredFramesPerSecond;
        var status = string.Format(CultureInfo.CurrentCulture, MachinePresentationConstants.StatusFormat, frame.Width, frame.ImageHeight, frequency, measuredFramesPerSecond);
        return executionRate?.EffectiveMegahertz is { } megahertz
            ? status + LocExtension.Get(MachinePresentationConstants.ExecutionRateResourceKey, megahertz,
                executionRate.Value.SpeedRatio * MachinePresentationConstants.PercentScale)
            : status;
    }
}
