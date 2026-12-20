using System.IO;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaInterface
{
    internal partial void Serialize(BinaryWriter writer, bool rollback)
    {
        writer.Write(_aica.ArmMemory.AicaInterrupt);
        writer.Write(_aica.ArmMemory.AicaRegisterL);
        writer.Write(_aica.ArmMemory.E68kOutput);
        writer.Write(_aica.ArmMemory.E68kRegisterL);
        writer.Write(_aica.ArmMemory.E68kRegisterM);
        writer.Write(MemoryMarshal.AsBytes(_aica.Arm.Reg[..((int)Arm7Register.RN_ARM_REG_COUNT - 1)]));
        writer.Write(_aica.Arm.ArmIrqEnable);
        writer.Write(_aica.Arm.ArmFiqEnable);
        writer.Write(_aica.Arm.ArmMode);
        writer.Write(_aica.Arm.Enabled);
        writer.Write(_aica.Arm.Arm7ClockTicks);

        _aica.Dsp.State.Serialize(writer);
        foreach (AicaTimer timer in _aica.Timers)
        {
            writer.Write(timer.CStep);
            writer.Write(timer.MStep);
        }

        if (!rollback)
            RamRegion.Serialize(writer);
        writer.Write(_vreg);
        writer.Write(_armReset);
        _aica.Rtc.Serialize(writer);
        writer.Write(_aica.Memory.RegisterBytes);
        _aica.SoundGenerator.SerializeChannels(writer);
    }

    internal partial void Deserialize(BinaryReader reader, int version, bool rollback)
    {
        _aica.ArmMemory.AicaInterrupt = reader.ReadBoolean();
        _aica.ArmMemory.AicaRegisterL = reader.ReadUInt32();
        _aica.ArmMemory.E68kOutput = reader.ReadBoolean();
        _aica.ArmMemory.E68kRegisterL = reader.ReadUInt32();
        _aica.ArmMemory.E68kRegisterM = reader.ReadUInt32();
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(_aica.Arm.Reg[..((int)Arm7Register.RN_ARM_REG_COUNT - 1)]));
        _aica.Arm.ArmIrqEnable = reader.ReadBoolean();
        _aica.Arm.ArmFiqEnable = reader.ReadBoolean();
        _aica.Arm.ArmMode = reader.ReadInt32();
        _aica.Arm.Enabled = reader.ReadBoolean();
        if (version >= 814)
            _aica.Arm.Arm7ClockTicks = reader.ReadInt32();
        else
            _aica.Arm.Arm7ClockTicks = 0;

        _aica.Dsp.State.Deserialize(reader, version, rollback);
        for (int i = 0; i < 3; i++)
        {
            _aica.Timers[i].CStep = reader.ReadInt32();
            _aica.Timers[i].MStep = reader.ReadUInt32();
        }

        if (!rollback)
        {
            RamRegion.Deserialize(reader);
            int padding = _aica.Configuration.Host.LegacyStatePadding(version);
            if (padding != 0)
                reader.BaseStream.ReadExactly(new byte[padding]);
        }

        _vreg = reader.ReadUInt32();
        _armReset = reader.ReadUInt32();
        _aica.Rtc.Deserialize(reader);
        reader.BaseStream.ReadExactly(_aica.Memory.RegisterBytes);
        _aica.SoundGenerator.DeserializeChannels(reader, version);
        _aica.ResynchronizeMainInterrupt();
    }
}
