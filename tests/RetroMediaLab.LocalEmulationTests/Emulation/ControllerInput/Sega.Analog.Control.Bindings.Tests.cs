using System.Reflection;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Sega.Common.Machines.Common.Functions;

namespace RetroMediaLab.Tests.Emulation.ControllerInput;

public sealed class SegaAnalogControlBindingsTests
{
    [Theory]
    [InlineData("SegaDreamcastController", true)]
    [InlineData("SegaSaturnThreeDControlPad", true)]
    [InlineData("SegaSaturnController", false)]
    [InlineData("SegaSaturnVirtuaStick", false)]
    public void OnlyAnalogPeripheralsDeclareOpposingAxisCommands(string category, bool analog)
    {
        var method = typeof(InputSettingsFunctions).GetMethod("CreatePeripheralControlBindings", BindingFlags.NonPublic | BindingFlags.Static)!;
        var type = Enum.Parse(method.GetParameters()[0].ParameterType, category);
        var bindings = Assert.IsAssignableFrom<IReadOnlyList<PeripheralControlBinding>>(method.Invoke(null, [type]));
        var axes = bindings.Where(binding => binding.ControlId is PeripheralControlIds.LeftStickX or PeripheralControlIds.LeftStickY).ToArray();
        Assert.Equal(analog ? 4 : 0, axes.Length);
        if (analog)
        {
            Assert.Contains(axes, binding => binding.CommandId == EmulationControllerCommandIds.LeftStickUp && binding.PositionId == PeripheralControlIds.Up);
            Assert.Contains(axes, binding => binding.CommandId == EmulationControllerCommandIds.LeftStickDown && binding.PositionId == PeripheralControlIds.Down);
            Assert.Contains(axes, binding => binding.CommandId == EmulationControllerCommandIds.LeftStickLeft && binding.PositionId == PeripheralControlIds.Left);
            Assert.Contains(axes, binding => binding.CommandId == EmulationControllerCommandIds.LeftStickRight && binding.PositionId == PeripheralControlIds.Right);
        }
    }
}
