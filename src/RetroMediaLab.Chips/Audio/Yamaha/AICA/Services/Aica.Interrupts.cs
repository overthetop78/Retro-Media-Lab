using RetroMediaLab.Chips.Common.Registers;
using System.Numerics;
using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.AicaMemory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    internal Action<bool>? MainInterruptChanged;
    private bool _mainInterruptAsserted;

    internal void ResynchronizeMainInterrupt()
    {
        _mainInterruptAsserted = (Memory.MCIEB->Full & Memory.MCIPD->Full) != 0;
        MainInterruptChanged?.Invoke(_mainInterruptAsserted);
    }

    private uint GetLevel(uint interrupt)
    {
        if (interrupt > 7)
            interrupt = 7;

        uint bit = 1u << (int)interrupt;
        uint result = 0;
        if ((Memory.CommonData->SCILV0 & bit) != 0)
            result = 1;
        if ((Memory.CommonData->SCILV1 & bit) != 0)
            result |= 2;
        if ((Memory.CommonData->SCILV2 & bit) != 0)
            result |= 4;
        return result;
    }

    private void UpdateArmInterrupts()
    {
        uint pending = Memory.SCIEB->Full & Memory.SCIPD->Full;
        int interrupt = BitOperations.TrailingZeroCount(pending);
        uint level = interrupt < 11 ? GetLevel((uint)interrupt) : 0;

        ArmMemory.InterruptChange(pending, level);
    }

    private bool UpdateSh4Interrupts()
    {
        bool pending = (Memory.MCIEB->Full & Memory.MCIPD->Full) != 0;
        if (_mainInterruptAsserted != pending)
        {
            _mainInterruptAsserted = pending;
            MainInterruptChanged?.Invoke(pending);
        }
        return pending;
    }

    internal void WriteTimerAndInterruptRegister<T>(uint register, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint bits = uint.CreateTruncating(data);
        switch (register)
        {
            case SCIEB_addr:
                Memory.SCIEB->Full = bits & 0x7FF;
                UpdateArmInterrupts();
                break;

            case SCIPD_addr:
                if ((bits & (1 << 5)) != 0)
                {
                    Memory.SCIPD->SCPU = 1;
                    UpdateArmInterrupts();
                }
                break;

            case SCIRE_addr:
                Memory.SCIPD->Full &= ~bits;
                UpdateArmInterrupts();
                break;

            case MCIEB_addr:
                Memory.MCIEB->Full = bits & 0x7FF;
                if (UpdateSh4Interrupts())
                    Arm.AvoidRaceCondition();
                break;

            case MCIPD_addr:
                if ((bits & (1 << 5)) != 0)
                {
                    Memory.MCIPD->SCPU = 1;
                    if (UpdateSh4Interrupts())
                        Arm.AvoidRaceCondition();
                }
                break;

            case MCIRE_addr:
                Memory.MCIPD->Full &= ~bits;
                UpdateSh4Interrupts();
                break;

            case TIMER_A:
                RegisterMemory.Write(Memory.Registers, register, data);
                Timers[0].RegisterWrite();
                break;

            case TIMER_B:
                RegisterMemory.Write(Memory.Registers, register, data);
                Timers[1].RegisterWrite();
                break;

            case TIMER_C:
                RegisterMemory.Write(Memory.Registers, register, data);
                Timers[2].RegisterWrite();
                break;

            case 0x288C:
                RegisterMemory.Write(Memory.Registers, register, data);
                AicaInternalDma();
                break;

            default:
                RegisterMemory.Write(Memory.Registers, register, data);
                break;
        }
    }
}
