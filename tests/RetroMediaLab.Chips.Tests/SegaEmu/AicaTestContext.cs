using System.Reflection;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Tests.SegaEmu;

internal sealed unsafe class AicaTestContext : IDisposable
{
    private readonly uint _aicaSize = AicaInterface.RamSize;
    private readonly uint _aicaMask = AicaInterface.RamMask;
    private readonly uint _size = Sh4DreamcastRuntime.Platform.AramSize;
    private readonly uint _mask = Sh4DreamcastRuntime.Platform.AramMask;
    private readonly byte[] _registers = AicaMemory.RegisterBytes.ToArray();
    private readonly Action<short, short>? _sampleOutput = AicaMachine.SampleOutput;
    private readonly AicaMachine.ExternalAudioReader? _externalAudio = AicaMachine.ReadExternalAudio;
    private readonly bool _dsp = AicaConfiguration.DspEnabled;
    private readonly Action<bool>? _mainInterrupt = Aica.MainInterruptChanged;
    private readonly byte[] _midi = Aica.MidiSendBuffer.ToArray();
    private readonly Action<byte>? _midiReceiver = (Action<byte>?)typeof(AicaMemory)
        .GetField("_midiReceiver", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null);
    private readonly FieldInfo[] _bindings = typeof(Sh4DreamcastRuntime).GetFields(BindingFlags.Static | BindingFlags.NonPublic)
        .Where(field => typeof(Delegate).IsAssignableFrom(field.FieldType)).ToArray();
    private readonly object?[] _previous;
    private bool _initialized, _ownsRam;
    internal AicaTestContext()
    {
        _previous = _bindings.Select(field => field.GetValue(null)).ToArray();
        Assert.True(AicaInterface.Ram == null, "The isolated fixture must own its audio RAM.");
        try
        {
            Sh4DreamcastRuntime.BindMachine(_ => { }, () => 0,
                () => throw new InvalidOperationException("This test does not execute a CPU."),
                () => false, () => false, () => { }, () => false, () => { }, (_, _) => { });
            Sh4DreamcastRuntime.Platform.AramSize = 2 * 1024 * 1024;
            Sh4DreamcastRuntime.Platform.AramMask = 2 * 1024 * 1024 - 1;
            AicaInterface.ConfigureRam(2 * 1024 * 1024, 2 * 1024 * 1024 - 1);
            _ownsRam = true;
            AicaInterface.RamRegion.Allocate(2 * 1024 * 1024);
            for (int i = 0; i < 32768; i++) ((short*)AicaInterface.Ram)[i] = (short)(i * 13);
            AicaMemory.RegisterBytes.Clear();
                Aica.MidiSendBuffer.Clear();
            _initialized = true;
            AicaMachine.ReadExternalAudio = null;
            AicaSoundGenerator.Init();
            AicaConfiguration.DspEnabled = false;
            AicaMemory.CommonData->MVOL = 15;
        }
        catch { Dispose(); throw; }
    }
    public void Dispose()
    {
        try { if (_initialized) AicaSoundGenerator.Term(); }
        finally
        {
            AicaMachine.SampleOutput = _sampleOutput;
            AicaMachine.ReadExternalAudio = _externalAudio;
            if (_ownsRam) AicaInterface.RamRegion.Free();
            AicaInterface.ConfigureRam(_aicaSize, _aicaMask);
            Sh4DreamcastRuntime.Platform.AramSize = _size;
            Sh4DreamcastRuntime.Platform.AramMask = _mask;
            _registers.CopyTo(AicaMemory.RegisterBytes);
            AicaConfiguration.DspEnabled = _dsp;
            Aica.MainInterruptChanged = _mainInterrupt;
            Aica.ResynchronizeMainInterrupt();
            Aica.MidiSendBuffer.Clear();
            foreach (byte value in _midi) Aica.MidiSendBuffer.Enqueue(value);
            AicaMemory.SetMidiReceiver(_midiReceiver);
            for (int i = 0; i < _bindings.Length; i++) _bindings[i].SetValue(null, _previous[i]);
        }
    }
}
