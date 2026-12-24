using System.Reflection;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

internal sealed unsafe class AicaTestContext : IDisposable
{
    private static readonly FieldInfo MidiInputFifoField = typeof(Aica)
        .GetField("_midiInputFifo", BindingFlags.Instance | BindingFlags.NonPublic)!;
    internal Queue<byte> MidiInputFifo => (Queue<byte>)MidiInputFifoField.GetValue(Core)!;
    internal Aica Core { get; } = new();
    internal Sh4Machine Cpu { get; } = new();
    private readonly uint _aicaSize;
    private readonly uint _aicaMask;
    private readonly uint _size;
    private readonly uint _mask;
    private readonly Action<Sh4Context, uint> _firmwareTrap;
    private readonly byte[] _registers;
    private readonly Action<short, short>? _sampleOutput;
    private readonly AicaChip.ExternalAudioReader? _externalAudio;
    private readonly bool _dsp;
    private readonly Action<bool>? _mainInterrupt;
    private readonly byte[] _midi;
    private readonly Action<byte>? _midiReceiver;
    private readonly FieldInfo[] _bindings = typeof(Sh4DreamcastRuntime).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
        .Where(field => typeof(Delegate).IsAssignableFrom(field.FieldType)).ToArray();
    private readonly object?[] _previous;
    private bool _initialized, _ownsRam;
    internal AicaTestContext()
    {
        _aicaSize = Core.Port.RamSize;
        _aicaMask = Core.Port.RamMask;
        _registers = Core.Memory.RegisterBytes.ToArray();
        _sampleOutput = Core.SoundGenerator.SampleOutput;
        _externalAudio = Core.ReadExternalAudio;
        _dsp = Core.Configuration.DspEnabled;
        _mainInterrupt = Core.MainInterruptChanged;
        _midi = MidiInputFifo.ToArray();
        _midiReceiver = (Action<byte>?)typeof(AicaMemory)
        .GetField("_midiReceiver", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Core.Memory);
        _size = Cpu.Runtime.Platform.AramSize;
        _mask = Cpu.Runtime.Platform.AramMask;
        _firmwareTrap = Cpu.Runtime.AddressSpace.FirmwareTrap;
        _previous = _bindings.Select(field => field.GetValue(Cpu.Runtime)).ToArray();
        Assert.True(Core.Port.Ram == null, "The isolated fixture must own its audio RAM.");
        try
        {
            Cpu.Runtime.BindMachine(_ => { }, () => 0,
                () => throw new InvalidOperationException("This test does not execute a CPU."),
                () => { }, () => false, () => { }, (_, _) => { });
            Cpu.Runtime.Platform.AramSize = 2 * 1024 * 1024;
            Cpu.Runtime.Platform.AramMask = 2 * 1024 * 1024 - 1;
            Core.Port.ConfigureRam(2 * 1024 * 1024, 2 * 1024 * 1024 - 1);
            _ownsRam = true;
            Core.Port.RamRegion.Allocate(2 * 1024 * 1024);
            for (int i = 0; i < 32768; i++) ((short*)Core.Port.Ram)[i] = (short)(i * 13);
            Core.Memory.RegisterBytes.Clear();
            MidiInputFifo.Clear();
            _initialized = true;
            Core.ReadExternalAudio = null;
            Core.SoundGenerator.Init();
            Core.Dsp.Init();
            Core.Configuration.DspEnabled = false;
            Core.Memory.CommonData->MVOL = 15;
        }
        catch { Dispose(); throw; }
    }
    public void Dispose()
    {
        try { if (_initialized) Core.Term(); }
        finally
        {
            Core.SoundGenerator.SampleOutput = _sampleOutput;
            Core.ReadExternalAudio = _externalAudio;
            if (_ownsRam) Core.Port.RamRegion.Free();
            Core.Port.ConfigureRam(_aicaSize, _aicaMask);
            Cpu.Runtime.Platform.AramSize = _size;
            Cpu.Runtime.Platform.AramMask = _mask;
            _registers.CopyTo(Core.Memory.RegisterBytes);
            Core.Configuration.DspEnabled = _dsp;
            Core.MainInterruptChanged = _mainInterrupt;
            Core.ResynchronizeMainInterrupt();
            MidiInputFifo.Clear();
            foreach (byte value in _midi) MidiInputFifo.Enqueue(value);
            Core.Memory.SetMidiReceiver(_midiReceiver);
            Cpu.Runtime.AddressSpace.FirmwareTrap = _firmwareTrap;
            for (int i = 0; i < _bindings.Length; i++) _bindings[i].SetValue(Cpu.Runtime, _previous[i]);
        }
    }
}
