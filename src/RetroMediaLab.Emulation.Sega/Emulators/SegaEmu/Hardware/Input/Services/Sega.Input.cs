using RetroMediaLab.Chips.IO.Yamaha.YM6046;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class SegaInput
{
    private readonly ISegaInputBus _bus;
    private Ym6046? _megaDriveIo;
    private readonly byte[] configuredPadTypes = new byte[SegaInputConstants.DeviceCount];
    private byte system_hw;
    private SegaInputDeviceConfiguration _deviceConfiguration = new();
    private uint mainCycles => _bus.MainCycles;
    private uint z80Cycles => _bus.Z80Cycles;
    private byte region_code => _bus.Region;
    private int viewportWidth => _bus.ViewportWidth;
    private int viewportHeight => _bus.ViewportHeight;
    private ushort v_counter => _bus.VerticalCounter;
    private uint hvc_latch { get => _bus.HvcLatch; set => _bus.HvcLatch = value; }
    private ReadOnlySpan<byte> reg => _bus.VdpRegisters.Span;
    private readonly byte[] io_reg = new byte[SegaInputConstants.IoRegisterCount];
    private ReadOnlySpan<byte> hctab => _bus.HorizontalCounterTable.Span;
    private void m68k_update_irq(uint level) => _bus.UpdateMainIrq(level);
    private static int abs(int value) => Math.Abs(value);

    public Span<byte> PortSystems => input.system;
    public Span<byte> ConfiguredPadTypes => configuredPadTypes;
    public ReadOnlySpan<byte> DeviceTypes => input.dev;
    public Span<ushort> DigitalInputs => input.pad;
    public Span<short> AnalogInputs => input.analog;
    public Span<int> OriginalPortSystems => old_system;
    public Memory<byte> IoRegisters => io_reg;
    public int GunOffsetX { get => input.x_offset; set => input.x_offset = value; }
    public int GunOffsetY { get => input.y_offset; set => input.y_offset = value; }

    public SegaInput(ISegaInputBus bus)
    {
        _bus = bus;
        Array.Fill(configuredPadTypes, SegaInputConstants.AutomaticPadSelection);
    }

    public void Initialize(byte hardware, SegaInputDeviceConfiguration configuration)
    {
        Configure(hardware, configuration);
        input_init();
    }
    public void Configure(byte hardware, SegaInputDeviceConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        system_hw = hardware;
        if (SystemHardware.IsSixteenBit(hardware)) _megaDriveIo ??= new Ym6046(io_reg);
        _deviceConfiguration = configuration;
    }
    public void Reset() => input_reset();
    public void Refresh() => input_refresh();
    public void EndFrame(uint cycles) => input_end_frame(cycles);
}
