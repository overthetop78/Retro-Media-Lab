using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe class AicaTimer
{
    [StructLayout(LayoutKind.Explicit)]
    private struct AicaTimerData
    {
        [FieldOffset(0)] internal uint Data;

        internal byte Count
        {
            readonly get => (byte)Data;
            set => Data = (Data & ~0xFFu) | value;
        }

        internal int Mode
        {
            readonly get => (int)((Data >> 8) & 7);
            set => Data = (Data & ~0x700u) | (((uint)value & 7) << 8);
        }
    }

    private AicaTimerData* _data;
    private AicaInterruptInfo* _armPending;
    private AicaInterruptInfo* _mainPending;
    private uint _id;
    internal int CStep;
    internal uint MStep;

    internal void Init(byte* registerBase, uint timer)
    {
        _data = (AicaTimerData*)&registerBase[0x2890 + timer * 4];
        _armPending = (AicaInterruptInfo*)(registerBase + Aica.SCIPD_addr);
        _mainPending = (AicaInterruptInfo*)(registerBase + Aica.MCIPD_addr);
        _id = timer;
        MStep = 1u << _data->Mode;
        CStep = (int)MStep;
    }

    internal void StepOneSample()
    {
        if (--CStep != 0)
            return;
        CStep = (int)MStep;
        _data->Count = unchecked((byte)(_data->Count + 1));
        if (_data->Count != 0)
            return;
        uint bit = 1u << (6 + (int)_id);
        _armPending->Full |= bit;
        _mainPending->Full |= bit;
    }

    internal void StepTimer(uint samples)
    {
        while (samples != 0)
        {
            StepOneSample();
            samples--;
        }
    }

    internal void RegisterWrite()
    {
        uint newStep = 1u << _data->Mode;
        if (newStep != MStep)
        {
            MStep = newStep;
            CStep = (int)MStep;
        }
    }
}
