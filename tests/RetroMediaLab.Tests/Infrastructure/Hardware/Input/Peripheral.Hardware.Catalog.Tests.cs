using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;
using RetroMediaLab.Infrastructure.Hardware.Input.Services;
namespace RetroMediaLab.Tests.Infrastructure.Hardware.Input;

public sealed class PeripheralHardwareCatalogTests
{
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
}
