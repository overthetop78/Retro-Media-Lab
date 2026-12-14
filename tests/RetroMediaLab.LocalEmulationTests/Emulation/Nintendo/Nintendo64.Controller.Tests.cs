using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Constants;
using RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Contracts;
using RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Enums;
using RetroMediaLab.Emulation.Nintendo.Common.Machines.Common.Functions;

namespace RetroMediaLab.Tests.Emulation.Nintendo;

public sealed class Nintendo64ControllerTests
{
    private const int FirstPortIndex = 0;
    private const uint ExpectedButtonMask = (1u << 0) | (1u << 1) | (1u << 3) | (1u << 4) | (1u << 10) | (1u << 11) | (1u << 12);
    private const string KeyboardA = "Keyboard:A";
    private const string KeyboardB = "Keyboard:B";
    private const string KeyboardC = "Keyboard:C";
    private const string KeyboardD = "Keyboard:D";
    private const string KeyboardE = "Keyboard:E";
    private const string KeyboardF = "Keyboard:F";
    private const string KeyboardG = "Keyboard:G";
    private const string KeyboardH = "Keyboard:H";
    private const string KeyboardI = "Keyboard:I";
    private const string KeyboardJ = "Keyboard:J";
    private const string KeyboardK = "Keyboard:K";

    [Fact]
    public void ProfilePublishesFourPortsAndEveryVisibleCommand()
    {
        var settings = InputSettingsFunctions.Describe(new MachineConfiguration(ModelConstants.Nintendo64, string.Empty));

        Assert.Equal(ModelConstants.Nintendo64ControllerPortCount, settings.ControllerPorts.Count);
        var choice = Assert.Single(settings.ControllerPorts[FirstPortIndex].ControllerChoices, item => item.Id == PeripheralCategory.Joystick.ToString());
        Assert.Equal(PeripheralHardwareIds.Nintendo64Pad, choice.DefaultVisualId);
        var ids = choice.BindingDefinitions!.Select(item => item.Id).ToHashSet();
        Assert.Contains(InputSettingsFunctionsConstants.Nintendo64A, ids);
        Assert.Contains(InputSettingsFunctionsConstants.Nintendo64B, ids);
        Assert.Contains(InputSettingsFunctionsConstants.Nintendo64CUp, ids);
        Assert.Contains(InputSettingsFunctionsConstants.Nintendo64CDown, ids);
        Assert.Contains(InputSettingsFunctionsConstants.Nintendo64CLeft, ids);
        Assert.Contains(InputSettingsFunctionsConstants.Nintendo64CRight, ids);
        Assert.Contains(InputSettingsFunctionsConstants.Nintendo64StickUp, ids);
        Assert.Contains(InputSettingsFunctionsConstants.Nintendo64StickDown, ids);
        Assert.Contains(InputSettingsFunctionsConstants.Nintendo64StickLeft, ids);
        Assert.Contains(InputSettingsFunctionsConstants.Nintendo64StickRight, ids);
        Assert.Contains(EmulationControllerCommandIds.L2, ids);
        Assert.All(choice.VisualCommandIds!, item => Assert.Contains(item.Value, ids));
    }

    [Fact]
    public void KeyboardBindingsReachMupenButtonsAndBothAnalogAxes()
    {
        var bindings = new Dictionary<string, string>
        {
            [InputSettingsFunctionsConstants.Nintendo64A] = KeyboardA,
            [InputSettingsFunctionsConstants.Nintendo64B] = KeyboardB,
            [InputSettingsFunctionsConstants.Nintendo64CRight] = KeyboardC,
            [InputSettingsFunctionsConstants.Nintendo64CUp] = KeyboardD,
            [InputSettingsFunctionsConstants.Nintendo64StickLeft] = KeyboardE,
            [InputSettingsFunctionsConstants.Nintendo64StickUp] = KeyboardF,
            [EmulationControllerCommandIds.L] = KeyboardG,
            [EmulationControllerCommandIds.R] = KeyboardH,
            [EmulationControllerCommandIds.L2] = KeyboardI,
            [EmulationControllerCommandIds.Start] = KeyboardJ,
            [EmulationControllerCommandIds.Up] = KeyboardK
        };
        var configuration = new InputConfiguration(Controllers: [new ControllerBinding(FirstPortIndex, PeripheralCategory.Joystick, Mappings: bindings)]);
        var snapshot = EmulationInputSnapshot.Empty with
        {
            Keys = new HashSet<EmulationKey>
            {
                EmulationKey.A, EmulationKey.B, EmulationKey.C, EmulationKey.D,
                EmulationKey.E, EmulationKey.F, EmulationKey.G, EmulationKey.H,
                EmulationKey.I, EmulationKey.J, EmulationKey.K
            }
        };

        var mapped = InputSnapshotFunctions.Apply(snapshot, ModelConstants.Nintendo64, configuration, false);
        var controller = mapped.Controllers[FirstPortIndex];

        Assert.Equal(ExpectedButtonMask, controller.Buttons);
        Assert.Equal(short.MinValue, controller.LeftX);
        Assert.Equal(short.MinValue, controller.LeftY);
        Assert.Equal(short.MinValue, controller.RightX);
        Assert.Equal(short.MinValue, controller.RightY);
    }

    [Theory]
    [InlineData(.625f, 8192)]
    [InlineData(.375f, -8192)]
    [InlineData(.5f, 0)]
    public void PhysicalStickKeepsIntermediateValues(float position, int expected)
    {
        var source = EmulationControllerState.Empty with { DeviceId = "pad", Controls = new(new Dictionary<string, float> { ["Axis0"] = position }) };
        var snapshot = EmulationInputSnapshot.Empty with { Controllers = [source] };
        var configuration = new InputConfiguration(Controllers:
        [
            new(FirstPortIndex, PeripheralCategory.Joystick, "pad", new Dictionary<string, string>
            {
                [InputSettingsFunctionsConstants.Nintendo64StickLeft] = "Controller:pad:Axis0Negative",
                [InputSettingsFunctionsConstants.Nintendo64StickRight] = "Controller:pad:Axis0Positive"
            })
        ]);
        var controller = InputSnapshotFunctions.Apply(snapshot, ModelConstants.Nintendo64, configuration, false).Controllers[FirstPortIndex];
        Assert.Equal(expected, controller.LeftX);
        Assert.Equal(default, controller.LeftY);
    }

    [Fact]
    public void OppositeDirectionsCancelAndUnassignedAxesStayInactive()
    {
        var source = EmulationControllerState.Empty with
        {
            RightX = short.MaxValue,
            LeftY = short.MaxValue
        };
        var snapshot = EmulationInputSnapshot.Empty with
        {
            Keys = new HashSet<EmulationKey> { EmulationKey.A, EmulationKey.B },
            Controllers = [source]
        };
        var configuration = new InputConfiguration(Controllers:
        [
            new ControllerBinding(FirstPortIndex, PeripheralCategory.Joystick,
                Mappings: new Dictionary<string, string>
                {
                    [InputSettingsFunctionsConstants.Nintendo64StickLeft] = KeyboardA,
                    [InputSettingsFunctionsConstants.Nintendo64StickRight] = KeyboardB
                })
        ]);

        var mapped = InputSnapshotFunctions.Apply(snapshot, ModelConstants.Nintendo64, configuration, false);

        Assert.Equal(default, mapped.Controllers[FirstPortIndex].LeftX);
        Assert.Equal(default, mapped.Controllers[FirstPortIndex].LeftY);
        Assert.Equal(default, mapped.Controllers[FirstPortIndex].RightX);
    }
    [Fact]
    public void Nintendo64PublishesEveryHardwareBinding()
    {
        var settings = InputSettingsFunctions.Describe(
            new MachineConfiguration(
                ModelConstants.Nintendo64,
                string.Empty));

        foreach (var port in settings.ControllerPorts)
        {
            var choice = Assert.Single(
                port.ControllerChoices,
                item => item.Id ==
                    PeripheralCategory.Joystick.ToString());

            var bindings = choice.GetControlBindings(
                PeripheralHardwareIds.Nintendo64Pad);

            Assert.Equal(18, bindings.Count);

            var commands = choice.BindingDefinitions!
                .Select(item => item.Id)
                .ToHashSet(StringComparer.Ordinal);

            Assert.All(
                bindings,
                binding => Assert.Contains(
                    binding.CommandId,
                    commands));

            Assert.Equal(
                bindings.Count,
                bindings
                    .Select(binding => (
                        binding.ControlId,
                        binding.PositionId))
                    .Distinct()
                    .Count());
        }
    }

    [Fact]
    public void Nintendo64CButtonsRemainIndependent()
    {
        var settings = InputSettingsFunctions.Describe(
            new MachineConfiguration(
                ModelConstants.Nintendo64,
                string.Empty));

        var choice = Assert.Single(
            settings.ControllerPorts[0].ControllerChoices,
            item => item.Id ==
                PeripheralCategory.Joystick.ToString());

        var bindings = choice.GetControlBindings(
            PeripheralHardwareIds.Nintendo64Pad);

        string[] controls =
        [
            PeripheralControlIds.CUp,
            PeripheralControlIds.CDown,
            PeripheralControlIds.CLeft,
            PeripheralControlIds.CRight
        ];

        foreach (var controlId in controls)
        {
            var binding = Assert.Single(
                bindings,
                item => item.ControlId == controlId);

            Assert.Null(binding.PositionId);
        }
    }

    [Fact]
    public void Nintendo64AnalogStickHasNoClickBinding()
    {
        var settings = InputSettingsFunctions.Describe(
            new MachineConfiguration(
                ModelConstants.Nintendo64,
                string.Empty));

        var choice = Assert.Single(
            settings.ControllerPorts[0].ControllerChoices,
            item => item.Id ==
                PeripheralCategory.Joystick.ToString());

        var bindings = choice.GetControlBindings(
            PeripheralHardwareIds.Nintendo64Pad);

        Assert.DoesNotContain(
            bindings,
            item => item.ControlId ==
                PeripheralControlIds.LeftStickClick);

        Assert.Equal(
            2,
            bindings.Count(item =>
                item.ControlId ==
                    PeripheralControlIds.LeftStickX));

        Assert.Equal(
            2,
            bindings.Count(item =>
                item.ControlId ==
                    PeripheralControlIds.LeftStickY));
    }
}
