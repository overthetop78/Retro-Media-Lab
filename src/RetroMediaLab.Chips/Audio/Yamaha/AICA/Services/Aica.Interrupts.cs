using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.ARM.ARMv3.ARM7;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.Audio.Yamaha.AICA.AicaMemory;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class Aica
{
    internal static Action<bool>? MainInterruptChanged;
    private static bool _mainInterruptAsserted;

    internal static void ResynchronizeMainInterrupt()
    {
        _mainInterruptAsserted = (MCIEB->Full & MCIPD->Full) != 0;
        MainInterruptChanged?.Invoke(_mainInterruptAsserted);
    }

    private static uint GetLevel(uint interrupt)
    {
        if (interrupt > 7)
            interrupt = 7;

        uint bit = 1u << (int)interrupt;
        uint result = 0;
        if ((CommonData->SCILV0 & bit) != 0)
            result = 1;
        if ((CommonData->SCILV1 & bit) != 0)
            result |= 2;
        if ((CommonData->SCILV2 & bit) != 0)
            result |= 4;
        return result;
    }

    private static void UpdateArmInterrupts()
    {
        uint pending = SCIEB->Full & SCIPD->Full;
        int interrupt = BitOperations.TrailingZeroCount(pending);
        uint level = interrupt < 11 ? GetLevel((uint)interrupt) : 0;

        AicaArmMemory.InterruptChange(pending, level);
    }

    private static bool UpdateSh4Interrupts()
    {
        bool pending = (MCIEB->Full & MCIPD->Full) != 0;
        if (_mainInterruptAsserted != pending)
        {
            _mainInterruptAsserted = pending;
            MainInterruptChanged?.Invoke(pending);
        }
        return pending;
    }

    internal static void WriteTimerAndInterruptRegister<T>(uint register, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint bits = uint.CreateTruncating(data);
        switch (register)
        {
            case SCIEB_addr:
                SCIEB->Full = bits & 0x7FF;
                UpdateArmInterrupts();
                break;

            case SCIPD_addr:
                if ((bits & (1 << 5)) != 0)
                {
                    SCIPD->SCPU = 1;
                    UpdateArmInterrupts();
                }
                break;

            case SCIRE_addr:
                SCIPD->Full &= ~bits;
                UpdateArmInterrupts();
                break;

            case MCIEB_addr:
                MCIEB->Full = bits & 0x7FF;
                if (UpdateSh4Interrupts())
                    Arm7Di.AvoidRaceCondition();
                break;

            case MCIPD_addr:
                if ((bits & (1 << 5)) != 0)
                {
                    MCIPD->SCPU = 1;
                    if (UpdateSh4Interrupts())
                        Arm7Di.AvoidRaceCondition();
                }
                break;

            case MCIRE_addr:
                MCIPD->Full &= ~bits;
                UpdateSh4Interrupts();
                break;

            case TIMER_A:
                Sh4HardwareRegisterMemory.Write(Registers, register, data);
                Timers[0].RegisterWrite();
                break;

            case TIMER_B:
                Sh4HardwareRegisterMemory.Write(Registers, register, data);
                Timers[1].RegisterWrite();
                break;

            case TIMER_C:
                Sh4HardwareRegisterMemory.Write(Registers, register, data);
                Timers[2].RegisterWrite();
                break;

            case 0x288C:
                Sh4HardwareRegisterMemory.Write(Registers, register, data);
                AicaInternalDma();
                break;

            default:
                Sh4HardwareRegisterMemory.Write(Registers, register, data);
                break;
        }
    }
}
