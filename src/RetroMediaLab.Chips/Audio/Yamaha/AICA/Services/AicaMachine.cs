using System.IO;
using RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

public static class AicaMachine
{
    public delegate void ExternalAudioReader(out int left, out int right);
    public static ExternalAudioReader? ReadExternalAudio { get; set; }

    public static void ConfigureArm7(bool useDynarec)
    {
#if !ARM7_DYNAREC_NONE
        Arm7Di.UseDynarec = useDynarec;
#endif
    }

    public static void ConfigureDsp(bool enabled, bool useDynarec)
    {
        AicaConfiguration.DspEnabled = enabled;
#if !AICA_DSP_DYNAREC_NONE
        if (useDynarec && !AicaDsp.UseDynarec)
            AicaDsp.State.Dirty = true;
        AicaDsp.UseDynarec = useDynarec;
#endif
    }

    public static void ConfigureRam(uint size, uint mask) => AicaInterface.ConfigureRam(size, mask);

    public static void Init() => AicaInterface.Init();
    public static void Reset(bool hard) => AicaInterface.Reset(hard);
    public static void Term() => AicaInterface.Term();
    public static Action<short, short>? SampleOutput
    {
        get => AicaSoundGenerator.SampleOutput;
        set => AicaSoundGenerator.SampleOutput = value;
    }

    public static void Serialize(BinaryWriter writer, bool rollback)
    {
        SerializeStatePrefix(writer, rollback);
        SerializeStateSuffix(writer);
    }
    public static void SerializeStatePrefix(BinaryWriter writer, bool rollback) => AicaInterface.Serialize(writer, rollback);
    public static void SerializeStateSuffix(BinaryWriter writer) => AicaSoundGenerator.SerializeTail(writer);
    public static void Deserialize(BinaryReader reader, int version, bool rollback)
    {
        DeserializeStatePrefix(reader, version, rollback);
        DeserializeStateSuffix(reader, version);
    }
    public static void DeserializeStatePrefix(BinaryReader reader, int version, bool rollback) => AicaInterface.Deserialize(reader, version, rollback);
    public static void DeserializeStateSuffix(BinaryReader reader, int version) => AicaSoundGenerator.DeserializeTail(reader, version);

    public static void WriteInterruptConfiguration(ushort enable, byte level0, byte level1, byte level2)
    {
        AicaInterface.WriteAicaRegister(Aica.SCIEB_addr, enable);
        AicaInterface.WriteAicaRegister(Aica.SCILV0_addr, level0);
        AicaInterface.WriteAicaRegister(Aica.SCILV1_addr, level1);
        AicaInterface.WriteAicaRegister(Aica.SCILV2_addr, level2);
    }
}
