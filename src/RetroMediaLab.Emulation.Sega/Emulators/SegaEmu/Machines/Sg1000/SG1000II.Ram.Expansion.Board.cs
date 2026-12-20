using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Buses;
using System.IO;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Video.Sega.VDP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Cartridge;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Audio;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;
using BlipBuffer = RetroMediaLab.Chips.Audio.Common.Resampling.BandLimitedBuffer;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sg1000;
internal sealed partial class Sg1000IIRamExpansionMachine : ISegaMachine, ICpuZ80Bus, IVdpBus, ISegaInputBus, ISmsCartridgeBus, IDisposable
{
    private Action<int> _executeFrame = null!;
    private int _mainCycles;
    private readonly SystemConfiguration config;
    private readonly CartridgeState cart;
    private readonly RomInformation rominfo = new();
    private readonly BackupRam _backup = new();
    private readonly Memory<byte>[] _readMap = new Memory<byte>[64];
    private readonly Memory<byte>[] _writeMap = new Memory<byte>[64];
    private long _nativeZ80MappingVersion;
    private void NativeZ80MappingChanged() => _nativeZ80MappingVersion = unchecked(_nativeZ80MappingVersion + 1);
    private readonly BytePageMap z80_readmap;
    private readonly byte[] work_ram = new byte[65536];
    private readonly SegaInput _input;
    private readonly Vdp _vdp;
    private SmsCartridge? _smsComponent;
    private SmsCartridge _sms => _smsComponent ??= new(this, cart, rominfo, _backup, new(_backup), _input, config.Sms, _readMap, _writeMap, work_ram, NativeZ80MappingChanged);

    private readonly BlipBuffer _mainAudio;
    private readonly Func<string, Stream?> _openFile;
    private readonly Func<int, Memory<byte>, int> _loadFirmware;
    private readonly CancellationToken _cancellation;
    private readonly bool _useDynamicCpuBlocks;
    private readonly bool _useNative68000Blocks;
    private CpuZ80<Sg1000IIRamExpansionMachine> _z80;
    private SoundUnit _sound = null!;
    private bool _disposed;
    private string _mediaPath = "";
    private uint mcycles_vdp;
    private byte zstate;
    private byte pause_b;
    private byte system_hw;
    private byte system_bios;
    private byte region_code;
    private uint system_clock = SystemHardware.NtscClock;
    private int _sampleRate;
    private double _frameRate;
    private Func<uint, byte> z80_readmem = null!;
    private Func<uint, byte> z80_readport = null!;
    private Action<uint, byte> z80_writemem = null!;
    private Action<uint, byte> z80_writeport = null!;
    public bool Has32X => false;
    public Action? PollInput { get; set; }
    public SegaInput Input => _input;
    public Vdp Video => _vdp;
    public BackupRam Backup => _backup;
    public RomInformation Information => rominfo;
    public byte Hardware => system_hw;
    public uint MasterClock => system_clock;
    public uint FrameCycles => mcycles_vdp;
    public double NominalFrameRate => (double)system_clock / (3420 * _vdp.lines_per_frame);

    private void ConfigureMachineAudio(int sampleRate, double frameRate)
    {
    }

    private void ResetMachineDevices()
    {
    }

    private void DisposeMachineDevices()
    {
    }

    private void FinishMachineAudioFrame(uint cycles)
    {
    }

    private Sg1000IIRamExpansionMachine(byte hardware, SystemConfiguration configuration, byte[] framebuffer, int width, int height, int pitch, int sampleRate, Func<string, Stream?> openFile, Func<int, Memory<byte>, int> loadFirmware, CancellationToken cancellation, bool useDynamicCpuBlocks = false, bool useNative68000Blocks = false)
    {
        config = configuration;
        system_hw = hardware;
        _sampleRate = sampleRate;
        _useDynamicCpuBlocks = useDynamicCpuBlocks;
        _useNative68000Blocks = useNative68000Blocks;
        cart = new(SystemHardware.IsSixteenBit(hardware) ? CartridgeState.MaximumRomCapacity : 0x800000);
        if (config.system == 0)
            config.system = hardware;
        _openFile = openFile;
        _loadFirmware = loadFirmware;
        _cancellation = cancellation;
        z80_readmap = new(_readMap, NativeZ80MappingChanged);
        _mainAudio = new(sampleRate / 10);
        _z80 = Functions.CpuConfigurationFunctions.CreateZ80(this, z80_irq_callback, _useDynamicCpuBlocks || _useNative68000Blocks);
        _input = new(this)
        {
            HasExtensionPort = config.HasExtensionPort
        };
        _vdp = new(hardware, this, config.Video, framebuffer, width, height, pitch);
    }

    private void InitializeSystem()
    {
        config.PadTypes.CopyTo(_input.ConfiguredPadTypes);
        InitializeMachineBus();
        _executeFrame = CreateFrameScheduler();
        _input.Configure(system_hw, Functions.InputConfigurationFunctions.Create(system_hw, romtype, rominfo.peripherals, cart.special));
        _input.InitializeIo();
        _vdp.system_hw = system_hw;
        _vdp.Initialize(vdp_pal);
        _sound = new(system_hw, config.Sound, _mainAudio, _vdp);
        SetAudioRate(_sampleRate, _frameRate);
    }

    public void Reset(bool hard = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        gen_reset(hard ? 1 : 0);
        if (hard)
        {
            _input.ResetIo();
            _vdp.Reset(GetVideoResetPreset());
            _sound.Reset();
            _sound.ResetOutput();
        }

        ResetMachineDevices();
    }

    public int RunFrame(Span<short> audio, bool skipVideo = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _cancellation.ThrowIfCancellationRequested();
        bool completed = false;
        try
        {
            _executeFrame(skipVideo ? 1 : 0);
            FinishMachineAudioFrame(mcycles_vdp);
            int count = _sound.UpdateAudio(mcycles_vdp, audio);
            completed = true;
            return count;
        }
        finally
        {
            if (!completed)
                Dispose();
        }
    }

    public void SetAudioRate(int sampleRate, double frameRate = 0)
    {
        _sampleRate = sampleRate;
        _frameRate = frameRate;
        _sound.SetOutputRate(sampleRate, frameRate, system_clock, vdp_pal != 0);
        ConfigureMachineAudio(sampleRate, frameRate);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        try
        {
            DisposeMachineDevices();
        }
        finally
        {
            try
            {
                _z80.Dispose();
            }
            finally
            {
                _z80.Cycles = uint.MaxValue;
                zstate = 0;
                _vdp.LineRendered = null;
                _vdp.ExternalOutputWidth = 0;
                Array.Clear(_readMap);
                Array.Clear(_writeMap);
                z80_readport = z80_readmem = null!;
                z80_writeport = z80_writemem = null!;
                _mainAudio.Clear();
                PollInput = null;
                _executeFrame = null!;
            }
        }
    }
}
