using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Timers;
using System.IO;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaInterface
{
    internal void Serialize(BinaryWriter writer, bool rollback, bool includeRtc = true)
    {
        writer.Write(_aica.ArmMemory.SourceInterruptPending);
        writer.Write(_aica.ArmMemory.SourceInterruptLevel);
        writer.Write(_aica.ArmMemory.ArmInterruptLatched);
        writer.Write(_aica.ArmMemory.ArmInterruptLevel);
        writer.Write(_aica.ArmMemory.ArmAcknowledgeRegister);
        writer.Write(MemoryMarshal.AsBytes(_aica.Arm.Reg[..((int)Arm7Register.RN_ARM_REG_COUNT - 1)]));
        writer.Write(_aica.Arm.ArmIrqEnable);
        writer.Write(_aica.Arm.ArmFiqEnable);
        writer.Write(_aica.Arm.ArmMode);
        writer.Write(_aica.Arm.Enabled);
        writer.Write(_aica.Arm.Arm7ClockTicks);

        _aica.Dsp.State.Serialize(writer);
        foreach (AicaTimer timer in _aica.Timers)
        {
            writer.Write(timer.SamplesUntilTick);
            writer.Write(timer.SamplesPerTick);
        }

        if (!rollback)
            RamRegion.Serialize(writer);
        writer.Write(_vreg);
        writer.Write(_armReset);
        _aica.Rtc.Serialize(writer, includeRtc);
        writer.Write(_aica.Memory.RegisterBytes);
        _aica.SoundGenerator.SerializeChannels(writer);
    }

    internal void Deserialize(BinaryReader reader, bool rollback, bool restoreRtc = true)
    {
        _aica.ArmMemory.SourceInterruptPending = reader.ReadBoolean();
        _aica.ArmMemory.SourceInterruptLevel = reader.ReadUInt32();
        _aica.ArmMemory.ArmInterruptLatched = reader.ReadBoolean();
        _aica.ArmMemory.ArmInterruptLevel = reader.ReadUInt32();
        _aica.ArmMemory.ArmAcknowledgeRegister = reader.ReadUInt32();
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(_aica.Arm.Reg[..((int)Arm7Register.RN_ARM_REG_COUNT - 1)]));
        _aica.Arm.ArmIrqEnable = reader.ReadBoolean();
        _aica.Arm.ArmFiqEnable = reader.ReadBoolean();
        _aica.Arm.ArmMode = reader.ReadInt32();
        _aica.Arm.Enabled = reader.ReadBoolean();
        _aica.Arm.Arm7ClockTicks = reader.ReadInt32();

        _aica.Dsp.State.Deserialize(reader);
        Span<(int SamplesUntilTick, uint SamplesPerTick)> timerPhases =
            stackalloc (int, uint)[_aica.Timers.Length];
        for (int index = 0; index < timerPhases.Length; index++)
            timerPhases[index] = (reader.ReadInt32(), reader.ReadUInt32());

        if (!rollback)
            RamRegion.Deserialize(reader);

        uint vreg = reader.ReadUInt32();
        uint armReset = reader.ReadUInt32();
        if (vreg > byte.MaxValue || (armReset & ~ArmResetMask) != 0)
            throw new InvalidDataException();
        _vreg = vreg;
        _armReset = armReset;
        _aica.Rtc.Deserialize(reader, restoreRtc);
        reader.BaseStream.ReadExactly(_aica.Memory.RegisterBytes);
        for (int index = 0; index < timerPhases.Length; index++)
            _aica.Timers[index].RestorePhase(timerPhases[index].SamplesUntilTick, timerPhases[index].SamplesPerTick);
        _aica.Dsp.RefreshRingBuffer();
        _aica.SoundGenerator.DeserializeChannels(reader);
        _aica.ResynchronizeMainInterrupt();
    }
}
