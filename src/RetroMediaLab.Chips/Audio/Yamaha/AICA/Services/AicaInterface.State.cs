using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Memory;
using RetroMediaLab.Chips.CPU.ARM.ARMv3.ARM7;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast;
using RetroMediaLab.Chips.Dreamcast.Holly;
using static RetroMediaLab.Chips.Dreamcast.Holly.HollySystemBus;
using static RetroMediaLab.Chips.Dreamcast.Holly.HollyInterruptId;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaInterface
{
    internal static partial void Serialize(BinaryWriter writer, bool rollback)
    {
        writer.Write(AicaArmMemory.AicaInterrupt);
        writer.Write(AicaArmMemory.AicaRegisterL);
        writer.Write(AicaArmMemory.E68kOutput);
        writer.Write(AicaArmMemory.E68kRegisterL);
        writer.Write(AicaArmMemory.E68kRegisterM);
        writer.Write(MemoryMarshal.AsBytes(Arm7Di.Reg[..((int)Arm7Register.RN_ARM_REG_COUNT - 1)]));
        writer.Write(Arm7Di.ArmIrqEnable);
        writer.Write(Arm7Di.ArmFiqEnable);
        writer.Write(Arm7Di.ArmMode);
        writer.Write(Arm7Di.Enabled);
        writer.Write(Arm7Di.Arm7ClockTicks);

        AicaDsp.State.Serialize(writer);
        foreach (AicaTimer timer in Aica.Timers)
        {
            writer.Write(timer.CStep);
            writer.Write(timer.MStep);
        }

        if (!rollback)
            RamRegion.Serialize(writer);
        writer.Write(_vreg);
        writer.Write(_armReset);
        AicaRtc.Serialize(writer);
        writer.Write(AicaMemory.RegisterBytes);
        AicaSoundGenerator.SerializeChannels(writer);
    }

    internal static partial void Deserialize(BinaryReader reader, int version, bool rollback)
    {
        AicaArmMemory.AicaInterrupt = reader.ReadBoolean();
        AicaArmMemory.AicaRegisterL = reader.ReadUInt32();
        AicaArmMemory.E68kOutput = reader.ReadBoolean();
        AicaArmMemory.E68kRegisterL = reader.ReadUInt32();
        AicaArmMemory.E68kRegisterM = reader.ReadUInt32();
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(Arm7Di.Reg[..((int)Arm7Register.RN_ARM_REG_COUNT - 1)]));
        Arm7Di.ArmIrqEnable = reader.ReadBoolean();
        Arm7Di.ArmFiqEnable = reader.ReadBoolean();
        Arm7Di.ArmMode = reader.ReadInt32();
        Arm7Di.Enabled = reader.ReadBoolean();
        if (version >= 814)
            Arm7Di.Arm7ClockTicks = reader.ReadInt32();
        else
            Arm7Di.Arm7ClockTicks = 0;

        AicaDsp.State.Deserialize(reader, version, rollback);
        for (int i = 0; i < 3; i++)
        {
            Aica.Timers[i].CStep = reader.ReadInt32();
            Aica.Timers[i].MStep = reader.ReadUInt32();
        }

        if (!rollback)
        {
            RamRegion.Deserialize(reader);
            if (Sh4DreamcastRuntime.Platform.IsAtomiswave && version < 825)
                reader.BaseStream.ReadExactly(new byte[6 * 1024 * 1024]);
        }

        _vreg = reader.ReadUInt32();
        _armReset = reader.ReadUInt32();
        AicaRtc.Deserialize(reader);
        reader.BaseStream.ReadExactly(AicaMemory.RegisterBytes);
        AicaSoundGenerator.DeserializeChannels(reader, version);
        Aica.ResynchronizeMainInterrupt();
    }
}
