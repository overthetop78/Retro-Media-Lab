using System.IO;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

public static class AicaMachine
{
    public static void Init() => AicaInterface.Init();
    public static void Reset(bool hard) => AicaInterface.Reset(hard);
    public static void Term() => AicaInterface.Term();
    public static void SetPeripheralTone(int on, int period) => AicaSoundGenerator.VmuBeep(on, period);
    public static void Serialize(BinaryWriter writer, bool rollback) => AicaInterface.Serialize(writer, rollback);
    public static void Deserialize(BinaryReader reader, int version, bool rollback) =>
        AicaInterface.Deserialize(reader, version, rollback);

    public static void WriteInterruptConfiguration(ushort enable, byte level0, byte level1, byte level2)
    {
        AicaInterface.WriteAicaRegister(Aica.SCIEB_addr, enable);
        AicaInterface.WriteAicaRegister(Aica.SCILV0_addr, level0);
        AicaInterface.WriteAicaRegister(Aica.SCILV1_addr, level1);
        AicaInterface.WriteAicaRegister(Aica.SCILV2_addr, level2);
    }
}
