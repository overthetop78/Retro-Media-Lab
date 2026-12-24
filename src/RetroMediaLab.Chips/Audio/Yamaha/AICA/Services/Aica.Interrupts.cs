using RetroMediaLab.Chips.Common.Registers;
using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    internal void ResynchronizeMainInterrupt()
    {
        _mainInterruptAsserted = (Memory.MCIEB->Full & Memory.MCIPD->Full) != 0;
        MainInterruptChanged?.Invoke(_mainInterruptAsserted);
    }

    private uint GetLevel(uint interrupt)
    {
        if (interrupt > LastInterruptLevelBit)
            interrupt = LastInterruptLevelBit;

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
        uint level = interrupt < InterruptSourceCount ? GetLevel((uint)interrupt) : 0;

        ArmMemory.InterruptChange(pending, level);
    }

    private bool UpdateMainInterrupts()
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
        uint alignedRegister = register & ~((uint)sizeof(T) - 1);
        uint registerAddress = alignedRegister & ~ControlRegisterSlotMask;
        int shift = (int)(alignedRegister & ControlRegisterSlotMask) * RegisterByteBits;
        uint writeMask = (sizeof(T) == sizeof(byte) ? byte.MaxValue :
            sizeof(T) == sizeof(ushort) ? ushort.MaxValue : uint.MaxValue) << shift;
        uint bits = (uint.CreateTruncating(data) << shift) & writeMask;
        uint sourceMask = writeMask & InterruptSourceMask;
        switch (registerAddress)
        {
            case SCIEB_addr:
                if (sourceMask == 0) break;
                Memory.SCIEB->Full = ((Memory.SCIEB->Full & ~sourceMask) | bits) & InterruptSourceMask;
                UpdateArmInterrupts();
                break;

            case SCIPD_addr:
                if ((bits & SoftwareInterruptRequestMask) != 0)
                {
                    Memory.SCIPD->SCPU = 1;
                    UpdateArmInterrupts();
                }
                break;

            case SCIRE_addr:
                if (sourceMask == 0) break;
                Memory.SCIPD->Full &= ~(bits & sourceMask);
                UpdateArmInterrupts();
                break;

            case MCIEB_addr:
                if (sourceMask == 0) break;
                Memory.MCIEB->Full = ((Memory.MCIEB->Full & ~sourceMask) | bits) & InterruptSourceMask;
                if (UpdateMainInterrupts())
                    Arm.AvoidRaceCondition();
                break;

            case MCIPD_addr:
                if ((bits & SoftwareInterruptRequestMask) != 0)
                {
                    Memory.MCIPD->SCPU = 1;
                    if (UpdateMainInterrupts())
                        Arm.AvoidRaceCondition();
                }
                break;

            case MCIRE_addr:
                if (sourceMask == 0) break;
                Memory.MCIPD->Full &= ~(bits & sourceMask);
                UpdateMainInterrupts();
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

            case InternalDmaControlAddress:
                RegisterMemory.Write(Memory.Registers, register, data);
                AicaInternalDma();
                break;

            default:
                RegisterMemory.Write(Memory.Registers, register, data);
                break;
        }
    }
}
