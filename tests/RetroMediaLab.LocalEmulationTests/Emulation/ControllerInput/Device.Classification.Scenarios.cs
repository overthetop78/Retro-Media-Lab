using RetroMediaLab.Infrastructure.Hardware.Input.Windows.RawGameController;
using RetroMediaLab.Infrastructure.Hardware.Input.Dictionaries.Peripherals;
using RetroMediaLab.Infrastructure.Hardware.Input.Windows.GameInput;
namespace RetroMediaLab.Tests.Emulation.ControllerInput;
internal static class DeviceClassificationScenarios
{
    public static void Duplicates()
    {
        GameInputDeviceDescriptor Describe(string id,
            string name,
            ushort vendor,
            ushort product) => new(id,
            name,
            name,
            "virtual-pnp",
            vendor,
            product,
            0,
            default,
            default,
            "root",
            Guid.Empty,
            default,
            new(){Page=1,
            Id=5},
            GameInputKind.Gamepad,
            default,
            default,
            "synthetic",
            [],
            [],
            null!,
            [],
            [],
            [],
            false,
            "",
            []);
        var primary = Describe("primary","Same Pad",42,93);
        var duplicate = Describe("fallback-one","Same Pad",42,93);
        var secondPad = duplicate with { Id="fallback-two" };
        var unknown = Describe("unknown","different",0,0);
        var distinct = RawGameControllerFallback.DistinctFallback([primary],new[]{duplicate,secondPad,unknown},item=>item);
        Assert.Equal(new[]{secondPad,unknown},distinct);
        Assert.Equal(new[]{duplicate,secondPad,unknown},RawGameControllerFallback.DistinctFallback([],new[]{duplicate,secondPad,unknown},item=>item));
        Assert.Empty(RawGameControllerFallback.DistinctFallback([primary],new[]{duplicate},item=>item));
        Assert.Empty(RawGameControllerFallback.DistinctFallback([primary],new[]{Describe("fallback"," same  PAD ",0,0)},item=>item));
        Assert.Empty(RawGameControllerFallback.DistinctFallback([primary],Array.Empty<GameInputDeviceDescriptor>(),item=>item));
    }
    public static void Known(ushort vendor, ushort product, string model, bool exact)
    {
        var result = PeripheralHardwareCatalog.Identify(vendor, product);
        Assert.NotNull(result);
        Assert.Equal(model, result.Definition.Id); Assert.Equal(exact, result.IsExactModelMatch);
        Assert.Same(result.Definition, PeripheralHardwareCatalog.Get(model));
    }
    public static void KnownPhysicalName(ushort vendor, ushort product)
    {
        var name = GameInputDeviceNameCatalog.ResolveProductName(vendor, product, "wrong windows name", "wrong database name", "wrong runtime name");
        Assert.False(string.IsNullOrWhiteSpace(name));
        Assert.DoesNotContain("wrong", name);
    }
    public static void Fallbacks()
    {
        Assert.Equal("Window Device",GameInputDeviceNameCatalog.ResolveProductName(0xfffe,1," Window Device ","Database Device","Runtime Device"));
        Assert.Equal("Database Device",GameInputDeviceNameCatalog.ResolveProductName(0xfffe,1,"","Database Device","Runtime Device"));
        Assert.Equal("Runtime Device",GameInputDeviceNameCatalog.ResolveProductName(0xfffe,1,null,null,"Runtime Device"));
        Assert.Equal("Controller FFFE:0001",GameInputDeviceNameCatalog.ResolveProductName(0xfffe,1,null,null,null));
    }
    public static void UnknownHardware()
    {
        Assert.Null(PeripheralHardwareCatalog.Identify(0x081f, 0xe401));
        Assert.Null(PeripheralHardwareCatalog.Identify(0xfffe, 1));
        Assert.Null(PeripheralHardwareCatalog.Identify(0, 0));
    }
    public static void Classification(uint kind, ushort page, ushort usage, bool expected)
    {
        var descriptor = new GameInputDeviceDescriptor("virtual",
            "synthetic",
            "synthetic",
            "virtual-pnp",
            0xfffe,
            1,
            0,
            default,
            default,
            "root",
            Guid.Empty,
            default,
            new() { Page = page,
            Id = usage },
            (GameInputKind)kind,
            default,
            default,
            "synthetic",
            [],
            [],
            null!,
            [],
            [],
            [],
            false,
            "",
            []);
        Assert.Equal(expected,GameInputDeviceClassifier.IsGamingController(descriptor)); Assert.Equal("FFFE:0001",descriptor.VidPid);
        Assert.Equal(expected,GameInputDeviceClassifier.IsGamingController(descriptor with { SupportedInput = descriptor.SupportedInput | GameInputKind.Keyboard | GameInputKind.Mouse }));
    }
}
