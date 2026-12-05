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

internal static unsafe partial class AicaRtc
{
    private static uint _rtcEnabled;
    private static uint _realTimeClock;

    internal static uint GetRtcNow()
    {
        const int epoch = (20 * 365 + 5) * 24 * 60 * 60;
        if (Sh4Configuration.RollbackEnabled)
            return epoch;

        long rawTime = NativeTime(null);
        NativeLocalTime(out NativeCalendar local, in rawTime);
        NativeUtcTime(out NativeCalendar utc, in rawTime);
        utc.IsDaylightSaving = -1;
        long timeOffset = NativeMakeTime(ref local) - NativeMakeTime(ref utc);
        return unchecked((uint)(epoch + rawTime + timeOffset));
    }

    internal static T ReadRegister<T>(uint address) where T : unmanaged, IBinaryInteger<T>
    {
        switch (address & 0xFF)
        {
            case 0:
                return T.CreateTruncating(_realTimeClock >> 16);
            case 4:
                return T.CreateTruncating(_realTimeClock & 0xFFFF);
            case 8:
                return T.Zero;
        }

        Trace.TraceWarning($"readRtcReg: invalid address {address:x} sz {sizeof(T)}");
        return T.Zero;
    }

    internal static void WriteRegister<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint bits = uint.CreateTruncating(data);
        switch (address & 0xFF)
        {
            case 0:
                if (_rtcEnabled != 0)
                {
                    _realTimeClock &= 0xFFFF;
                    _realTimeClock |= (bits & 0xFFFF) << 16;
                    _rtcEnabled = 0;
                }
                break;
            case 4:
                if (_rtcEnabled != 0)
                {
                    _realTimeClock &= 0xFFFF0000;
                    _realTimeClock |= bits & 0xFFFF;
                }
                break;
            case 8:
                _rtcEnabled = bits & 1;
                break;
            default:
                Trace.TraceWarning($"writeRtcReg: invalid address {address:x} sz {sizeof(T)} data {bits:x}");
                break;
        }
    }

    internal static void AdvanceSecond() => _realTimeClock++;

    internal static void Init() => _realTimeClock = GetRtcNow();

    internal static void Reset(bool hard)
    {
        if (hard) Init();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeCalendar
    {
        internal int Second;
        internal int Minute;
        internal int Hour;
        internal int Day;
        internal int Month;
        internal int Year;
        internal int Weekday;
        internal int YearDay;
        internal int IsDaylightSaving;
    }

    [DllImport("ucrtbase.dll", EntryPoint = "_time64", CallingConvention = CallingConvention.Cdecl)]
    private static extern long NativeTime(long* target);

    [DllImport("ucrtbase.dll", EntryPoint = "_localtime64_s", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeLocalTime(out NativeCalendar result, in long time);

    [DllImport("ucrtbase.dll", EntryPoint = "_gmtime64_s", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeUtcTime(out NativeCalendar result, in long time);

    [DllImport("ucrtbase.dll", EntryPoint = "_mktime64", CallingConvention = CallingConvention.Cdecl)]
    private static extern long NativeMakeTime(ref NativeCalendar time);
}
