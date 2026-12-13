using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralSvgCommandBuilder
{
    internal static IReadOnlyList<PeripheralSvgCommand> Build(
        IReadOnlyList<PeripheralSvgInteraction> interactions,
        IReadOnlyList<PeripheralControlBinding> bindings)
    {
        var result = new List<PeripheralSvgCommand>();

        foreach (var binding in bindings)
        {
            foreach (var interaction in interactions)
            {
                if (!string.Equals(
                        binding.ControlId,
                        interaction.ControlId,
                        StringComparison.Ordinal))
                {
                    continue;
                }

                if (!string.Equals(
                        binding.PositionId,
                        interaction.PositionId,
                        StringComparison.Ordinal))
                {
                    continue;
                }

                result.Add(new PeripheralSvgCommand(
                    binding.CommandId,
                    interaction));
            }
        }

        return result.AsReadOnly();
    }
}
