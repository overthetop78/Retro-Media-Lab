using RetroMediaLab.Infrastructure.Hardware.Input.Constants;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;
using RetroMediaLab.Infrastructure.Hardware.Input.Services;
namespace RetroMediaLab.Tests.Infrastructure.Hardware.Input;

public sealed class PeripheralHardwareCatalogTests
{
    [Theory]
    [InlineData(PeripheralHardwareIds.Saturn, 0, 0, 10)]
    [InlineData(PeripheralHardwareIds.Saturn3D, 2, 2, 12)]
    [InlineData(PeripheralHardwareIds.Dreamcast, 2, 2, 10)]
    [InlineData(PeripheralHardwareIds.Nintendo64Pad, 2, 0, 13)]
    public void ConsoleDefinitionsKeepTheirRealAnalogCapabilities(string id, int axes, int triggers, int count)
    {
        var definition = PeripheralHardwareCatalog.Get(id);
        Assert.Equal(count, definition.Controls.Count);
        Assert.Equal(axes, definition.Controls.Count(control => control.AxisRange == PeripheralAxisRange.Bipolar));
        Assert.Equal(triggers, definition.Controls.Count(control => control.AxisRange == PeripheralAxisRange.Unipolar));
        Assert.DoesNotContain(definition.Controls, control => control.Id == PeripheralControlIds.LeftStickClick || control.Id == PeripheralControlIds.RightStickClick);
        Assert.False(definition.ControlsDocumented);
    }

    [Fact]
    public void NintendoCButtonsAreFourDigitalControlsNotASecondStick()
    {
        var definition = PeripheralHardwareCatalog.Get(PeripheralHardwareIds.Nintendo64Pad);
        foreach (var id in new[] { PeripheralControlIds.CUp, PeripheralControlIds.CDown, PeripheralControlIds.CLeft, PeripheralControlIds.CRight })
            Assert.Equal(PeripheralControlKind.Button, Assert.Single(definition.Controls, control => control.Id == id).Kind);
        Assert.DoesNotContain(definition.Controls, control => control.GroupId == PeripheralControlIds.RightStick);
        Assert.Empty(definition.Identities);
    }

    [Theory]
    [InlineData(PeripheralHardwareIds.Xbox360, 18)]
    [InlineData(PeripheralHardwareIds.XboxOne, 18)]
    [InlineData(PeripheralHardwareIds.XboxSeries, 19)]
    [InlineData(PeripheralHardwareIds.XboxRematchCore, 19)]
    [InlineData(PeripheralHardwareIds.SonyDualShock4, 20)]
    [InlineData(PeripheralHardwareIds.SonyDualSense, 21)]
    public void HardwareControlsDeclareNormalizedAxesWithoutClaimingCompleteDocumentation(string id, int count)
    {
        var definition = PeripheralHardwareCatalog.Get(id);
        Assert.False(definition.ControlsDocumented);
        Assert.Equal(count, definition.Controls.Count);
        var axis = Assert.Single(definition.Controls, control => control.Id == PeripheralControlIds.LeftStickY);
        Assert.Equal(PeripheralControlKind.Axis, axis.Kind);
        Assert.Equal(PeripheralAxisRange.Bipolar, axis.AxisRange);
        Assert.Equal(-1, axis.Minimum);
        Assert.Equal(1, axis.Maximum);
        Assert.Equal(PeripheralControlIds.Down, axis.NegativeDirectionId);
        Assert.Equal(PeripheralControlIds.Up, axis.PositiveDirectionId);
        Assert.Equal(PeripheralControlIds.LeftStick, axis.GroupId);
        var trigger = Assert.Single(definition.Controls, control => control.Id == PeripheralControlIds.LeftTrigger);
        Assert.Equal(PeripheralAxisRange.Unipolar, trigger.AxisRange);
        Assert.Equal(0, trigger.Minimum);
        Assert.Equal(1, trigger.Maximum);
    }

    [Theory]
    [InlineData(PeripheralHardwareIds.SonyDualShock4, "Share", false)]
    [InlineData(PeripheralHardwareIds.SonyDualSense, "Create", true)]
    public void SonyLabelsAndTouchControlsKeepTheirOwnHardwareIdentity(string id, string selectName, bool mute)
    {
        var controls = PeripheralHardwareCatalog.Get(id).Controls;
        var cross = Assert.Single(controls, control => control.Id == PeripheralControlIds.A);
        Assert.Equal("Controllers.Hardware.Cross", cross.Name.Value);
        Assert.False(cross.Name.IsInvariant);
        Assert.Equal(selectName, Assert.Single(controls, control => control.Id == PeripheralControlIds.Select).Name.Value);
        Assert.Equal("L2", Assert.Single(controls, control => control.Id == PeripheralControlIds.LeftTrigger).Name.Value);
        var surface = Assert.Single(controls, control => control.Id == PeripheralControlIds.TouchPad);
        Assert.Equal(PeripheralControlKind.TouchSurface, surface.Kind);
        Assert.True(surface.SupportsMultipleContacts);
        Assert.Equal(2, surface.MaximumContacts);
        Assert.Equal(PeripheralControlKind.Button, Assert.Single(controls, control => control.Id == PeripheralControlIds.TouchPadClick).Kind);
        Assert.Equal(mute, controls.Any(control => control.Id == PeripheralControlIds.MicrophoneMute));
    }

    [Fact]
    public void XboxOneIsManuallySelectableWithoutUnverifiedUsbIdentity()
    {
        var definition = PeripheralHardwareCatalog.Get(PeripheralHardwareIds.XboxOne);
        Assert.Equal("Xbox One Controller", definition.Name);
        Assert.Equal("Microsoft", definition.Manufacturer);
        Assert.Empty(definition.Identities);
        Assert.Contains(new PeripheralMachineAssociation("Microsoft", "Xbox One"), definition.AssociatedMachines);
    }

    [Theory]
    [InlineData(PeripheralHardwareIds.Xbox360, 29)]
    [InlineData(PeripheralHardwareIds.XboxOne, 29)]
    [InlineData(PeripheralHardwareIds.XboxSeries, 30)]
    [InlineData(PeripheralHardwareIds.XboxRematchCore, 29)]
    [InlineData(PeripheralHardwareIds.SonyDualShock4, 29)]
    [InlineData(PeripheralHardwareIds.SonyDualSense, 29)]
    public void StandardGamepadMappingsUseGameInputSources(string id, int count)
    {
        Assert.True(PeripheralHardwareCatalog.TryGetPhysicalMapping(id, "gameinput", null, out var mapping));
        Assert.NotNull(mapping);
        Assert.Equal(count, mapping.Controls.Count);
        Assert.Equal(id == PeripheralHardwareIds.XboxSeries, mapping.Controls.Any(control => control.ControlId == PeripheralControlIds.Share));
        var button = Assert.Single(mapping.Controls, control => control.ControlId == PeripheralControlIds.A);
        Assert.Equal("gamepad:button:2", button.SourceId);
        var up = Assert.Single(mapping.Controls, control => control.ControlId == PeripheralControlIds.DirectionalPad && control.PositionId == PeripheralControlIds.Up);
        Assert.Equal("gamepad:button:6", up.SourceId);
        Assert.DoesNotContain(mapping.Controls, control => control.SourceId is "gamepad:button:14" or "gamepad:button:15");
        var trigger = Assert.Single(mapping.Controls, control => control.ControlId == PeripheralControlIds.LeftTrigger);
        Assert.Equal(0f, trigger.Minimum);
    }

    [Fact]
    public void HostServiceSharesDefinitionsThroughSdkContract()
    {
        IPeripheralHardwareCatalog service = new PeripheralHardwareCatalogService();
        Assert.Same(PeripheralHardwareCatalog.All, service.All);
        Assert.True(service.TryGet(PeripheralHardwareIds.XboxSeries, out var definition));
        Assert.Same(PeripheralHardwareCatalog.Get(PeripheralHardwareIds.XboxSeries), definition);
        Assert.Same(definition, service.Get(definition.Id));
        Assert.False(service.TryGet("unregistered-device", out var missing));
        Assert.Null(missing);
        Assert.Contains(definition, service.ByCategory(PeripheralHardwareCategory.Gamepad));
        Assert.Contains(definition, service.ByManufacturer("mICROSOFT"));
        Assert.Contains(definition, service.ByMachine("mICROSOFT", "XBOX SERIES X"));
        Assert.DoesNotContain(typeof(PeripheralHardwareDefinition).Assembly.GetReferencedAssemblies(), reference => reference.Name == "retromedialab.infrastructure");
        Assert.Contains(typeof(PeripheralHardwareCatalogService).Assembly.GetReferencedAssemblies(), reference => reference.Name == "retromedialab.emulation");
    }

    [Theory]
    [InlineData(0x0810, 0xE501, "mega-drive-6-usb-replica", "mega-drive-6")]
    [InlineData(0x0079, 0x0006, "nintendo-64-usb-replica", "nintendo-64-pad")]
    public void UsbReplicasKeepTheirOwnIdentityAndShareOnlyLayout(ushort vendor, ushort product, string id, string layout)
    {
        var match = PeripheralHardwareCatalog.Identify(vendor, product);
        Assert.NotNull(match);
        Assert.True(match.IsExactModelMatch);
        Assert.Equal(id, match.Definition.Id);
        Assert.Equal("Unknown", match.Definition.Manufacturer);
        Assert.Equal(layout, match.Definition.LayoutId);
        Assert.NotEqual(layout, match.Definition.Id);
        Assert.Empty(match.Definition.AssociatedMachines);
        Assert.False(match.Definition.ControlsDocumented);
        Assert.Empty(match.Definition.Controls);
        Assert.Contains(match.Definition, PeripheralHardwareCatalog.FindByHardwareIdentity(vendor, product));
    }
    [Theory]
    [InlineData(PeripheralHardwareIds.Xbox360)]
    [InlineData(PeripheralHardwareIds.XboxOne)]
    [InlineData(PeripheralHardwareIds.XboxSeries)]
    [InlineData(PeripheralHardwareIds.XboxRematchCore)]
    [InlineData(PeripheralHardwareIds.SonyDualShock4)]
    [InlineData(PeripheralHardwareIds.SonyDualSense)]
    public void PhysicalMappingsReferenceDeclaredControls(
        string peripheralId)
    {
        var definition =
            PeripheralHardwareCatalog.Get(peripheralId);

        Assert.True(
            PeripheralHardwareCatalog.TryGetPhysicalMapping(
                peripheralId,
                PeripheralPhysicalBackendIds.GameInput,
                null,
                out var mapping));

        Assert.NotNull(mapping);

        Assert.NotEmpty(mapping.Controls);

        foreach (var binding in mapping.Controls)
        {
            var control = Assert.Single(
                definition.Controls,
                item => item.Id == binding.ControlId);

            if (binding.PositionId is not { } position)
                continue;

            bool declaredPosition =
                control.Positions.Any(
                    item => item.Id == position)

                || control.NegativeDirectionId == position

                || control.PositiveDirectionId == position;

            Assert.True(
                declaredPosition,
                $"{peripheralId}: {control.Id}/{position}");
        }

        Assert.Equal(
            mapping.Controls.Count,

            mapping.Controls
                .Select(item => (
                    item.ControlId,
                    item.PositionId))
                .Distinct()
                .Count());
    }

    [Fact]
    public void CatalogControlsHaveUniqueIdentifiers()
    {
        foreach (var definition in
            PeripheralHardwareCatalog.All.Values)
        {
            Assert.Equal(
                definition.Controls.Count,

                definition.Controls
                    .Select(control => control.Id)
                    .Distinct(StringComparer.Ordinal)
                    .Count());
        }
    }

    [Fact]
    public void CatalogAxesHaveValidNormalizedRanges()
    {
        foreach (var definition in
            PeripheralHardwareCatalog.All.Values)
        {
            foreach (var control in definition.Controls)
            {
                if (control.Kind != PeripheralControlKind.Axis)
                    continue;

                switch (control.AxisRange)
                {
                    case PeripheralAxisRange.Bipolar:

                        Assert.Equal(-1d, control.Minimum);
                        Assert.Equal(1d, control.Maximum);
                        Assert.Equal(0d, control.Neutral);

                        break;

                    case PeripheralAxisRange.Unipolar:

                        Assert.Equal(0d, control.Minimum);
                        Assert.Equal(1d, control.Maximum);
                        Assert.Equal(0d, control.Neutral);

                        break;
                }
            }
        }
    }
    [Theory]
    [InlineData(PeripheralHardwareIds.Xbox360, 6, 2)]
    [InlineData(PeripheralHardwareIds.XboxOne, 6, 2)]
    [InlineData(PeripheralHardwareIds.XboxSeries, 6, 2)]
    [InlineData(PeripheralHardwareIds.XboxRematchCore, 6, 2)]
    [InlineData(PeripheralHardwareIds.SonyDualShock4, 6, 2)]
    [InlineData(PeripheralHardwareIds.SonyDualSense, 6, 2)]
    [InlineData(PeripheralHardwareIds.Dreamcast, 4, 0)]
    [InlineData(PeripheralHardwareIds.Saturn, 0, 0)]
    [InlineData(PeripheralHardwareIds.Saturn3D, 4, 0)]
    [InlineData(PeripheralHardwareIds.Nintendo64Pad, 2, 0)]
    [InlineData(PeripheralHardwareIds.NintendoGameCubePad, 6, 0)]
    [InlineData(PeripheralHardwareIds.NintendoGameCubeWaveBird, 6, 0)]
    public void GamepadExposesExpectedAnalogControls(
        string peripheralId,
        int expectedAxes,
        int expectedStickClicks)
    {
        var definition =
            PeripheralHardwareCatalog.Get(peripheralId);

        Assert.Equal(
            expectedAxes,
            definition.AxisCount);

        Assert.Equal(
            expectedStickClicks,

            definition.Controls.Count(control =>
                control.Kind == PeripheralControlKind.Button

                && control.Id is
                    PeripheralControlIds.LeftStickClick
                    or PeripheralControlIds.RightStickClick));
    }
}
