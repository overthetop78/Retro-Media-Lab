using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Timers;

internal sealed partial class AicaTimer
{
    [StructLayout(LayoutKind.Explicit)]
    private struct AicaTimerData
    {
        [FieldOffset(0)] internal uint Data;

        internal byte Count
        {
            readonly get => (byte)Data;
            set => Data = (Data & ~TimerCounterMask) | value;
        }

        internal readonly int Mode => (int)((Data >> TimerModeShift) & TimerModeMask);
    }
}
