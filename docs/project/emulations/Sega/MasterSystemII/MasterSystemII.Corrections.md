# MasterSystemII - corrections de compilation

## Corrections faites

CS0649 : suppression du champ _flatZ80Memory jamais affecte dans ces variantes, et du chemin toujours inactif qui le consultait. Le mapping cartouche utilise conserve exactement sa politique. Les chemins plats actifs SC3000/SF7000 restent presents.

### MasterSystem/Board/MasterSystemII.Board.Initialization.cs

Code remplacé
```csharp
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MasterSystem;
internal sealed partial class MasterSystemIIMachine
{
    private void InitializeEightBitMapping(bool sg1000Console = false)
    {
        config.Sms.Sg1000Console = sg1000Console;
        z80_init(0, z80_irq_callback);
        sms_cart_init();
        ConfigureZ80Ports();
    }

    private bool _flatZ80Memory;
    private void UseMasterSystemPorts()
    {
        z80_writeport = z80_ms_port_w;
        z80_readport = z80_ms_port_r;
    }

    private void gen_reset(int hard_reset)
    {
        unchecked
        {
            if ((hard_reset != 0))
            {
                MainCycles = (((((unchecked((int)(lines_per_frame)) - 192) + 159) - (27 * unchecked((int)(vdp_pal)))) * 3420) + 1004);
                FillMemory(new ArrayPointer<byte>(work_ram), 0, 65536);
            }
            else
            {
                MainCycles = unchecked((int)(unchecked((uint)((unchecked((double)((3420 * unchecked((int)(lines_per_frame))))) * (unchecked((double)(rand())) / unchecked((double)(2147483647))))))));
                fm_reset(unchecked((uint)(0)));
            }

            MainCycles = ((MainCycles / 7) * 7);
            Z80Cycles = unchecked((uint)(((MainCycles / 15) * 15)));
            {
                if (((unchecked((int)(system_hw)) == 16) || (((unchecked((int)(system_hw)) & 32) != 0) && (unchecked((int)(region_code)) == 0))))
                {
                    FillMemory(new ArrayPointer<byte>(work_ram), 240, 65536);
                }

                sms_cart_reset();
            }

            z80_reset();
            if ((hard_reset != 0))
            {
                if (((unchecked((int)(system_hw)) & (32 | 64)) != 0))
                {
                    if (((!((unchecked((int)(config.bios)) & 1) != 0)) || (!((unchecked((int)(system_bios)) & (32 | 64)) != 0))))
                    {
                        Z80StackPointer = 57328;
                    }
                }
            }
        }
    }

    private int z80_irq_callback(int param)
    {
        unchecked
        {
            return (-1);
        }
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MasterSystem;
internal sealed partial class MasterSystemIIMachine
{
    private void InitializeEightBitMapping(bool sg1000Console = false)
    {
        config.Sms.Sg1000Console = sg1000Console;
        z80_init(0, z80_irq_callback);
        sms_cart_init();
        ConfigureZ80Ports();
    }

    private void UseMasterSystemPorts()
    {
        z80_writeport = z80_ms_port_w;
        z80_readport = z80_ms_port_r;
    }

    private void gen_reset(int hard_reset)
    {
        unchecked
        {
            if ((hard_reset != 0))
            {
                MainCycles = (((((unchecked((int)(lines_per_frame)) - 192) + 159) - (27 * unchecked((int)(vdp_pal)))) * 3420) + 1004);
                FillMemory(new ArrayPointer<byte>(work_ram), 0, 65536);
            }
            else
            {
                MainCycles = unchecked((int)(unchecked((uint)((unchecked((double)((3420 * unchecked((int)(lines_per_frame))))) * (unchecked((double)(rand())) / unchecked((double)(2147483647))))))));
                fm_reset(unchecked((uint)(0)));
            }

            MainCycles = ((MainCycles / 7) * 7);
            Z80Cycles = unchecked((uint)(((MainCycles / 15) * 15)));
            {
                if (((unchecked((int)(system_hw)) == 16) || (((unchecked((int)(system_hw)) & 32) != 0) && (unchecked((int)(region_code)) == 0))))
                {
                    FillMemory(new ArrayPointer<byte>(work_ram), 240, 65536);
                }

                sms_cart_reset();
            }

            z80_reset();
            if ((hard_reset != 0))
            {
                if (((unchecked((int)(system_hw)) & (32 | 64)) != 0))
                {
                    if (((!((unchecked((int)(config.bios)) & 1) != 0)) || (!((unchecked((int)(system_bios)) & (32 | 64)) != 0))))
                    {
                        Z80StackPointer = 57328;
                    }
                }
            }
        }
    }

    private int z80_irq_callback(int param)
    {
        unchecked
        {
            return (-1);
        }
    }
}

```

### MasterSystem/Buses/MasterSystemII.Board.Chip.Wiring.cs

Code remplacé
```csharp
using RetroMediaLab.Chips.Common.Registers;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MasterSystem;
internal sealed partial class MasterSystemIIMachine : ICpuZ80NativeMemoryBus
{
    private ArrayPointer<byte> io_reg => new(_input.IoRegisters);
    private ArrayPointer<ushort> input_pad => new(_input.DigitalInputs);
    private byte ym2413 => unchecked((byte)config.Sound.Ym2413Mode);
    private uint psg_preamp => config.Sound.PsgPreamp;
    private byte[] reg => _vdp.reg;
    private uint[] fifo_cycles => _vdp.fifo_cycles;
    private uint dma_length { get => _vdp.dma_length; set => _vdp.dma_length = value; }
    private byte vdp_pal { get => _vdp.vdp_pal; set => _vdp.vdp_pal = value; }
    private byte hint_pending { get => _vdp.hint_pending; set => _vdp.hint_pending = value; }
    private byte vint_pending { get => _vdp.vint_pending; set => _vdp.vint_pending = value; }
    private byte h_counter { get => _vdp.h_counter; set => _vdp.h_counter = value; }
    private byte interlaced { get => _vdp.interlaced; set => _vdp.interlaced = value; }
    private byte im2_flag { get => _vdp.im2_flag; set => _vdp.im2_flag = value; }
    private byte odd_frame { get => _vdp.odd_frame; set => _vdp.odd_frame = value; }
    private ushort status { get => _vdp.status; set => _vdp.status = value; }
    private ushort v_counter { get => _vdp.v_counter; set => _vdp.v_counter = value; }
    private ushort vscroll { get => _vdp.vscroll; set => _vdp.vscroll = value; }
    private ushort lines_per_frame => _vdp.lines_per_frame;
    private int viewport_w { get => _vdp.ViewportWidth; set => _vdp.ViewportWidth = value; }
    private int viewport_h { get => _vdp.ViewportHeight; set => _vdp.ViewportHeight = value; }
    private int viewport_x { get => _vdp.ViewportX; set => _vdp.ViewportX = value; }
    private int viewport_y { get => _vdp.ViewportY; set => _vdp.ViewportY = value; }
    private int viewport_ow { get => _vdp.PreviousViewportWidth; set => _vdp.PreviousViewportWidth = value; }
    private int viewport_oh { get => _vdp.PreviousViewportHeight; set => _vdp.PreviousViewportHeight = value; }
    private int viewport_changed { get => _vdp.ViewportChanged; set => _vdp.ViewportChanged = value; }
    private int overscan => config.Video.overscan;
    private int gg_extra => config.Video.gg_extra;

    private void z80_init(int index, Func<int, int> callback)
    {
        var previous = _z80;
        try
        {
            _z80 = Functions.CpuConfigurationFunctions.CreateZ80(this, callback, _useDynamicCpuBlocks || _useNative68000Blocks);
        }
        finally
        {
            previous?.Dispose();
        }
    }

    private void z80_run(uint cycles) => _z80.Run(cycles);
    private void z80_reset() => _z80.Reset();
    private void z80_set_nmi_line(uint state) => _z80.SetNmiLine(state);
    private void sms_cart_init()
    {
        _sms.Initialize();
        z80_readmem = _sms.ReadMemory;
        z80_writemem = _sms.WriteMemory;
    }

    private void sms_cart_reset() => _sms.Reset();
    private void fm_reset(uint cycles) => _sound.ResetFm(cycles);
    private uint fm_read(uint cycles, uint address) => _sound.ReadFm(cycles, address);
    private void fm_write(uint cycles, uint address, uint data) => _sound.WriteFm(cycles, address, data);
    private void psg_write(uint cycles, uint data) => _sound.WritePsg(cycles, data);
    private void psg_config(uint cycles, uint preamp, uint pan) => _sound.ConfigurePsg(cycles, preamp, pan);
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
    private bool PauseInterruptPressed => system_hw switch
    {
        SystemHardware.Sg1000 or SystemHardware.Sg1000II or SystemHardware.Sg1000IIExtendedRam or SystemHardware.MarkIII or SystemHardware.MasterSystem or SystemHardware.MasterSystemII or SystemHardware.PowerBaseConverter => ConsolePausePressed,
        _ => (input_pad[0] & 0x80) != 0
    };

    private uint io_z80_read(uint address)
    {
        uint data = _input.ReadZ80(address);
        // The Master System I RESET switch pulls bit 4 of the second I/O port low.
        return system_hw == SystemHardware.MasterSystem && address == 1 && ConsoleResetPressed ? data & ~0x10u : data;
    }

    private void io_z80_write(uint address, uint data, uint cycles) => _input.WriteZ80(address, data, cycles);
    private void input_refresh() => _input.Refresh();
    private void input_end_frame(uint cycles) => _input.EndFrame(cycles);
    private void osd_input_update() => PollInput?.Invoke();
    private uint vdp_z80_data_r() => _vdp.ReadZ80Data();
    private uint vdp_z80_ctrl_r(uint cycles) => _vdp.ReadZ80Control(cycles);
    private uint vdp_hvc_r(uint cycles) => _vdp.ReadCounters(cycles);
    private void vdp_z80_data_w(uint data) => _vdp.WriteZ80Data(data);
    private void vdp_sms_ctrl_w(uint data) => _vdp.WriteSmsControl(data);
    private void vdp_dma_update(uint cycles) => _vdp.UpdateDma(cycles);
    private void blank_line(int line, int offset, int width) => _vdp.BlankLine(line, offset, width);
    private void render_line(int line) => _vdp.RenderLine(line);
    private void render_obj(int line) => _vdp.RenderObjects(line);
    private void parse_satb(int line) => _vdp.ParseSprites(line);
    private void SelectMode5Renderers() => _vdp.SelectMode5Renderers();
    private static void FillMemory(ArrayPointer<byte> destination, int data, int length) => destination.Bytes(length).Fill((byte)data);
    private static int rand() => Random.Shared.Next(int.MaxValue);
    Memory<byte>[] ICpuZ80Bus.ReadMap => _readMap;

    byte ICpuZ80Bus.ReadMemory(int address) => z80_readmem((uint)address);
    void ICpuZ80Bus.WriteMemory(int address, byte value) => z80_writemem((uint)address, value);
    byte ICpuZ80Bus.ReadPort(int port) => z80_readport((uint)port);
    void ICpuZ80Bus.WritePort(int port, byte value) => z80_writeport((uint)port, value);
    bool ICpuZ80NativeMemoryBus.TryGetNativeMemoryVersion(out long version)
    {
        bool ram = false;
        bool eightBit = _smsComponent is not null;
        int policy = ram || _flatZ80Memory ? 15 : eightBit ? _smsComponent!.NativeMemoryPolicy : 0;
        version = unchecked((_nativeZ80MappingVersion << 12) | ((long)system_hw << 4) | (uint)policy);
        return ram || _flatZ80Memory || eightBit;
    }

    void ICpuZ80NativeMemoryBus.GetNativeMemory(int page, out ReadOnlyMemory<byte> read, out Memory<byte> write)
    {
        if (_flatZ80Memory)
        {
            read = _readMap[page];
            write = _writeMap[page];
            return;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(page);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(page, 63);
        if (_smsComponent is not null)
            _smsComponent.GetNativeMemory(page, out read, out write);
        else
        {
            read = default;
            write = default;
        }
    }

    int IVdpBus.MainCycles { get => MainCycles; set => MainCycles = value; }

    int IVdpBus.MainInstructionCycles => 0;

    uint IVdpBus.Z80Cycles { get => Z80Cycles; set => Z80Cycles = value; }

    byte IVdpBus.Z80IrqState { get => (byte)Z80IrqState; set => Z80IrqState = value; }

    byte IVdpBus.Z80BusState { get => zstate; set => zstate = value; }

    uint IVdpBus.VideoCycles => mcycles_vdp;

    bool IVdpBus.SuppressScanlineRendering => (work_ram[0x1ffb] & cart.special & 1) != 0;

    bool IVdpBus.SkipFirstDmaWord(byte sourceHigh) => false;
    ReadOnlyMemory<byte> IVdpBus.DmaReadWindow => work_ram;

    ushort IVdpBus.ReadDmaIoWord(uint address) => throw new NotSupportedException();
    private VdpResetPreset GetVideoResetPreset()
    {
        if ((system_hw & SystemHardware.MasterSystem) != 0 && ((config.bios & 1) == 0 || (system_bios & SystemHardware.MasterSystem) == 0))
            return VdpResetPreset.Mode4;
        if (system_hw is SystemHardware.MegaDrive or SystemHardware.MegaCd && (config.bios & 1) != 0 && (system_bios & SystemHardware.MegaDrive) == 0)
            return VdpResetPreset.Mode5;
        return VdpResetPreset.None;
    }

    void IVdpBus.SetMainIrq(uint level)
    {
    }

    void IVdpBus.SetMainIrqDelay(uint level)
    {
    }

    void IVdpBus.SetZ80Irq(uint level) => _z80.SetIrqLine(level);
    uint IVdpBus.ReadDmaWord(uint address) => throw new NotSupportedException();
    uint ISegaInputBus.MainCycles => unchecked((uint)MainCycles);

    uint ISegaInputBus.Z80Cycles => Z80Cycles;

    byte ISegaInputBus.Region => region_code;

    int ISegaInputBus.ViewportWidth => viewport_w;

    int ISegaInputBus.ViewportHeight => viewport_h;

    ushort ISegaInputBus.VerticalCounter => v_counter;

    uint ISegaInputBus.HvcLatch { get => _vdp.hvc_latch; set => _vdp.hvc_latch = value; }

    byte ISegaInputBus.VersionPins => (byte)(config.bios & 1);

    bool ISegaInputBus.BootRomMapped => new ArrayPointer<byte>(_readMap[0]).Same(new ArrayPointer<byte>(cart.rom, 0x400000));

    void ISegaInputBus.SetPsgPanning(uint cycles, uint panning) => psg_config(cycles, psg_preamp, panning);
    void ISegaInputBus.SwitchSmsCartridge(byte mode) => _sms.Switch(mode);
    ReadOnlyMemory<byte> ISegaInputBus.VdpRegisters => reg;

    ReadOnlyMemory<byte> ISegaInputBus.HorizontalCounterTable => _vdp.HorizontalCounterTable;

    void ISegaInputBus.UpdateMainIrq(uint level)
    {
    }
}

```

Nouveau code
```csharp
using RetroMediaLab.Chips.Common.Registers;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using System.Buffers.Binary;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MasterSystem;
internal sealed partial class MasterSystemIIMachine : ICpuZ80NativeMemoryBus
{
    private ArrayPointer<byte> io_reg => new(_input.IoRegisters);
    private ArrayPointer<ushort> input_pad => new(_input.DigitalInputs);
    private byte ym2413 => unchecked((byte)config.Sound.Ym2413Mode);
    private uint psg_preamp => config.Sound.PsgPreamp;
    private byte[] reg => _vdp.reg;
    private uint[] fifo_cycles => _vdp.fifo_cycles;
    private uint dma_length { get => _vdp.dma_length; set => _vdp.dma_length = value; }
    private byte vdp_pal { get => _vdp.vdp_pal; set => _vdp.vdp_pal = value; }
    private byte hint_pending { get => _vdp.hint_pending; set => _vdp.hint_pending = value; }
    private byte vint_pending { get => _vdp.vint_pending; set => _vdp.vint_pending = value; }
    private byte h_counter { get => _vdp.h_counter; set => _vdp.h_counter = value; }
    private byte interlaced { get => _vdp.interlaced; set => _vdp.interlaced = value; }
    private byte im2_flag { get => _vdp.im2_flag; set => _vdp.im2_flag = value; }
    private byte odd_frame { get => _vdp.odd_frame; set => _vdp.odd_frame = value; }
    private ushort status { get => _vdp.status; set => _vdp.status = value; }
    private ushort v_counter { get => _vdp.v_counter; set => _vdp.v_counter = value; }
    private ushort vscroll { get => _vdp.vscroll; set => _vdp.vscroll = value; }
    private ushort lines_per_frame => _vdp.lines_per_frame;
    private int viewport_w { get => _vdp.ViewportWidth; set => _vdp.ViewportWidth = value; }
    private int viewport_h { get => _vdp.ViewportHeight; set => _vdp.ViewportHeight = value; }
    private int viewport_x { get => _vdp.ViewportX; set => _vdp.ViewportX = value; }
    private int viewport_y { get => _vdp.ViewportY; set => _vdp.ViewportY = value; }
    private int viewport_ow { get => _vdp.PreviousViewportWidth; set => _vdp.PreviousViewportWidth = value; }
    private int viewport_oh { get => _vdp.PreviousViewportHeight; set => _vdp.PreviousViewportHeight = value; }
    private int viewport_changed { get => _vdp.ViewportChanged; set => _vdp.ViewportChanged = value; }
    private int overscan => config.Video.overscan;
    private int gg_extra => config.Video.gg_extra;

    private void z80_init(int index, Func<int, int> callback)
    {
        var previous = _z80;
        try
        {
            _z80 = Functions.CpuConfigurationFunctions.CreateZ80(this, callback, _useDynamicCpuBlocks || _useNative68000Blocks);
        }
        finally
        {
            previous?.Dispose();
        }
    }

    private void z80_run(uint cycles) => _z80.Run(cycles);
    private void z80_reset() => _z80.Reset();
    private void z80_set_nmi_line(uint state) => _z80.SetNmiLine(state);
    private void sms_cart_init()
    {
        _sms.Initialize();
        z80_readmem = _sms.ReadMemory;
        z80_writemem = _sms.WriteMemory;
    }

    private void sms_cart_reset() => _sms.Reset();
    private void fm_reset(uint cycles) => _sound.ResetFm(cycles);
    private uint fm_read(uint cycles, uint address) => _sound.ReadFm(cycles, address);
    private void fm_write(uint cycles, uint address, uint data) => _sound.WriteFm(cycles, address, data);
    private void psg_write(uint cycles, uint data) => _sound.WritePsg(cycles, data);
    private void psg_config(uint cycles, uint preamp, uint pan) => _sound.ConfigurePsg(cycles, preamp, pan);
    public bool ConsolePausePressed { private get; set; }
    public bool ConsoleResetPressed { private get; set; }
    private bool PauseInterruptPressed => system_hw switch
    {
        SystemHardware.Sg1000 or SystemHardware.Sg1000II or SystemHardware.Sg1000IIExtendedRam or SystemHardware.MarkIII or SystemHardware.MasterSystem or SystemHardware.MasterSystemII or SystemHardware.PowerBaseConverter => ConsolePausePressed,
        _ => (input_pad[0] & 0x80) != 0
    };

    private uint io_z80_read(uint address)
    {
        uint data = _input.ReadZ80(address);
        // The Master System I RESET switch pulls bit 4 of the second I/O port low.
        return system_hw == SystemHardware.MasterSystem && address == 1 && ConsoleResetPressed ? data & ~0x10u : data;
    }

    private void io_z80_write(uint address, uint data, uint cycles) => _input.WriteZ80(address, data, cycles);
    private void input_refresh() => _input.Refresh();
    private void input_end_frame(uint cycles) => _input.EndFrame(cycles);
    private void osd_input_update() => PollInput?.Invoke();
    private uint vdp_z80_data_r() => _vdp.ReadZ80Data();
    private uint vdp_z80_ctrl_r(uint cycles) => _vdp.ReadZ80Control(cycles);
    private uint vdp_hvc_r(uint cycles) => _vdp.ReadCounters(cycles);
    private void vdp_z80_data_w(uint data) => _vdp.WriteZ80Data(data);
    private void vdp_sms_ctrl_w(uint data) => _vdp.WriteSmsControl(data);
    private void vdp_dma_update(uint cycles) => _vdp.UpdateDma(cycles);
    private void blank_line(int line, int offset, int width) => _vdp.BlankLine(line, offset, width);
    private void render_line(int line) => _vdp.RenderLine(line);
    private void render_obj(int line) => _vdp.RenderObjects(line);
    private void parse_satb(int line) => _vdp.ParseSprites(line);
    private void SelectMode5Renderers() => _vdp.SelectMode5Renderers();
    private static void FillMemory(ArrayPointer<byte> destination, int data, int length) => destination.Bytes(length).Fill((byte)data);
    private static int rand() => Random.Shared.Next(int.MaxValue);
    Memory<byte>[] ICpuZ80Bus.ReadMap => _readMap;

    byte ICpuZ80Bus.ReadMemory(int address) => z80_readmem((uint)address);
    void ICpuZ80Bus.WriteMemory(int address, byte value) => z80_writemem((uint)address, value);
    byte ICpuZ80Bus.ReadPort(int port) => z80_readport((uint)port);
    void ICpuZ80Bus.WritePort(int port, byte value) => z80_writeport((uint)port, value);
    bool ICpuZ80NativeMemoryBus.TryGetNativeMemoryVersion(out long version)
    {
        bool eightBit = _smsComponent is not null;
        int policy = eightBit ? _smsComponent!.NativeMemoryPolicy : 0;
        version = unchecked((_nativeZ80MappingVersion << 12) | ((long)system_hw << 4) | (uint)policy);
        return eightBit;
    }

    void ICpuZ80NativeMemoryBus.GetNativeMemory(int page, out ReadOnlyMemory<byte> read, out Memory<byte> write)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(page);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(page, 63);
        if (_smsComponent is not null)
            _smsComponent.GetNativeMemory(page, out read, out write);
        else
        {
            read = default;
            write = default;
        }
    }

    int IVdpBus.MainCycles { get => MainCycles; set => MainCycles = value; }

    int IVdpBus.MainInstructionCycles => 0;

    uint IVdpBus.Z80Cycles { get => Z80Cycles; set => Z80Cycles = value; }

    byte IVdpBus.Z80IrqState { get => (byte)Z80IrqState; set => Z80IrqState = value; }

    byte IVdpBus.Z80BusState { get => zstate; set => zstate = value; }

    uint IVdpBus.VideoCycles => mcycles_vdp;

    bool IVdpBus.SuppressScanlineRendering => (work_ram[0x1ffb] & cart.special & 1) != 0;

    bool IVdpBus.SkipFirstDmaWord(byte sourceHigh) => false;
    ReadOnlyMemory<byte> IVdpBus.DmaReadWindow => work_ram;

    ushort IVdpBus.ReadDmaIoWord(uint address) => throw new NotSupportedException();
    private VdpResetPreset GetVideoResetPreset()
    {
        if ((system_hw & SystemHardware.MasterSystem) != 0 && ((config.bios & 1) == 0 || (system_bios & SystemHardware.MasterSystem) == 0))
            return VdpResetPreset.Mode4;
        if (system_hw is SystemHardware.MegaDrive or SystemHardware.MegaCd && (config.bios & 1) != 0 && (system_bios & SystemHardware.MegaDrive) == 0)
            return VdpResetPreset.Mode5;
        return VdpResetPreset.None;
    }

    void IVdpBus.SetMainIrq(uint level)
    {
    }

    void IVdpBus.SetMainIrqDelay(uint level)
    {
    }

    void IVdpBus.SetZ80Irq(uint level) => _z80.SetIrqLine(level);
    uint IVdpBus.ReadDmaWord(uint address) => throw new NotSupportedException();
    uint ISegaInputBus.MainCycles => unchecked((uint)MainCycles);

    uint ISegaInputBus.Z80Cycles => Z80Cycles;

    byte ISegaInputBus.Region => region_code;

    int ISegaInputBus.ViewportWidth => viewport_w;

    int ISegaInputBus.ViewportHeight => viewport_h;

    ushort ISegaInputBus.VerticalCounter => v_counter;

    uint ISegaInputBus.HvcLatch { get => _vdp.hvc_latch; set => _vdp.hvc_latch = value; }

    byte ISegaInputBus.VersionPins => (byte)(config.bios & 1);

    bool ISegaInputBus.BootRomMapped => new ArrayPointer<byte>(_readMap[0]).Same(new ArrayPointer<byte>(cart.rom, 0x400000));

    void ISegaInputBus.SetPsgPanning(uint cycles, uint panning) => psg_config(cycles, psg_preamp, panning);
    void ISegaInputBus.SwitchSmsCartridge(byte mode) => _sms.Switch(mode);
    ReadOnlyMemory<byte> ISegaInputBus.VdpRegisters => reg;

    ReadOnlyMemory<byte> ISegaInputBus.HorizontalCounterTable => _vdp.HorizontalCounterTable;

    void ISegaInputBus.UpdateMainIrq(uint level)
    {
    }
}

```

Validation : builds Dreamcast/Sega refaits en Debug, DebugOptimized et Release ; 0 avertissement, 0 erreur dans les trois configurations. Corrections non commitees apres 90ca63a4e5.

