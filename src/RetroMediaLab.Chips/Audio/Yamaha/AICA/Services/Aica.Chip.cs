using System.IO;
using System.Numerics;
using System.Runtime.ExceptionServices;
using RetroMediaLab.Chips.Memory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

public sealed class AicaChip
{
    private readonly Aica _core = new();
    public RamRegion RamRegion => _core.Port.RamRegion;
    public unsafe byte* Ram => _core.Port.Ram;
    public uint RamSize => _core.Port.RamSize;
    public uint RamMask => _core.Port.RamMask;
    public Action<bool>? MainInterruptChanged
    {
        get => _core.Port.MainInterruptChanged;
        set => _core.Port.MainInterruptChanged = value;
    }
    public void SynchronizeMainInterrupt() => _core.Port.SynchronizeMainInterrupt();
    public T ReadAicaRegister<T>(uint address) where T : unmanaged, IBinaryInteger<T>
        => _core.Port.ReadAicaRegister<T>(address);
    public void WriteAicaRegister<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
        => _core.Port.WriteAicaRegister(address, data);
    public T ReadRtcRegister<T>(uint address) where T : unmanaged, IBinaryInteger<T>
        => _core.Port.ReadRtcRegister<T>(address);
    public void WriteRtcRegister<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
        => _core.Port.WriteRtcRegister(address, data);

    public delegate void ExternalAudioReader(out int left, out int right);
    public ExternalAudioReader? ReadExternalAudio
    {
        get => _core.ReadExternalAudio;
        set => _core.ReadExternalAudio = value;
    }

    public void ConfigureArm7(bool useDynarec)
    {
        _core.Arm.UseDynarec = useDynarec;
    }

    public void ConfigureDsp(bool enabled, bool useDynarec)
    {
        _core.Configuration.DspEnabled = enabled;
        _core.Dsp.UseDynarec = useDynarec;
    }

    public void ConfigureRam(uint size, uint mask) => _core.Port.ConfigureRam(size, mask);
    public void AdvanceArm7(uint samples) => _core.Arm.Run(samples);
    public uint LastAdvancedSamples => _core.Arm.LastAdvancedSamples;
    /// <summary>Requests a return from the active call after a complete audio sample.</summary>
    public void RequestExecutionExit() => _core.Arm.RequestExecutionExit();

    /// <summary>Releases native execution resources on their owner while retaining ARM and DSP state.</summary>
    public void ReleaseExecutionResources()
    {
        Exception? failure = null;
        try { _core.Arm.ReleaseExecutionResources(); }
        catch (Exception error) { failure = error; }
        finally
        {
            try { _core.Dsp.ReleaseExecutionResources(); }
            catch (Exception error)
            {
                failure = failure is null ? error : new AggregateException(failure, error);
            }
        }
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }
    public void AdvanceRtcSecond() => _core.Rtc.AdvanceSecond();
    public uint GetRtcNow() => _core.Rtc.GetRtcNow();

    public void BindHostInputs(AicaHostInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(inputs.RollbackEnabled);
        ArgumentNullException.ThrowIfNull(inputs.VerifyCondition);
        _core.Configuration.HostInputs = inputs;
    }

    public void Init()
    {
        _ = _core.Configuration.Host;
        _core.Port.Init();
    }
    public void Reset(bool hard) => _core.Port.Reset(hard);
    public void Term()
    {
        try { _core.Port.Term(); }
        finally { _core.Configuration.HostInputs = null; }
    }
    public Action<short, short>? SampleOutput
    {
        get => _core.SoundGenerator.SampleOutput;
        set => _core.SoundGenerator.SampleOutput = value;
    }

    public void Serialize(BinaryWriter writer, bool rollback)
    {
        SerializeStatePrefix(writer, rollback);
        SerializeStateSuffix(writer);
    }
    public void SerializeStatePrefix(BinaryWriter writer, bool rollback) => SerializeStatePrefix(writer, rollback, includeRtc: true);
    public void SerializeStatePrefix(BinaryWriter writer, bool rollback, bool includeRtc) => _core.Port.Serialize(writer, rollback, includeRtc);
    public void SerializeStateSuffix(BinaryWriter writer) => _core.SerializeMidiState(writer);
    public void Deserialize(BinaryReader reader, bool rollback)
    {
        DeserializeStatePrefix(reader, rollback);
        DeserializeStateSuffix(reader);
    }
    public void DeserializeStatePrefix(BinaryReader reader, bool rollback) => DeserializeStatePrefix(reader, rollback, restoreRtc: true);
    public void DeserializeStatePrefix(BinaryReader reader, bool rollback, bool restoreRtc) => _core.Port.Deserialize(reader, rollback, restoreRtc);
    public void DeserializeStateSuffix(BinaryReader reader) => _core.DeserializeMidiState(reader);

    public void WriteInterruptConfiguration(ushort enable, byte level0, byte level1, byte level2)
    {
        _core.Port.WriteAicaRegister(Aica.SCIEB_addr, enable);
        _core.Port.WriteAicaRegister(Aica.SCILV0_addr, level0);
        _core.Port.WriteAicaRegister(Aica.SCILV1_addr, level1);
        _core.Port.WriteAicaRegister(Aica.SCILV2_addr, level2);
    }
}
