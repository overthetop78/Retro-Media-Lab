using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Rtc;

internal sealed unsafe partial class AicaRtc
{
    internal AicaRtc(Func<bool> rollbackEnabled)
    {
        ArgumentNullException.ThrowIfNull(rollbackEnabled);
        _rollbackEnabled = rollbackEnabled;
    }

    internal uint GetRtcNow()
    {
        if (_rollbackEnabled())
            return RtcEpochOffsetSeconds;

        DateTimeOffset now = DateTimeOffset.Now;
        return unchecked((uint)(RtcEpochOffsetSeconds + now.ToUnixTimeSeconds() +
            (long)now.Offset.TotalSeconds));
    }

    internal T ReadRegister<T>(uint address) where T : unmanaged, IBinaryInteger<T>
    {
        switch (address & RtcRegisterAddressMask)
        {
            case RtcHighWordAddress:
                return T.CreateTruncating(_realTimeClock >> RtcWordBits);
            case RtcLowWordAddress:
                return T.CreateTruncating(_realTimeClock & ushort.MaxValue);
            case RtcWriteEnableAddress:
                return T.Zero;
        }

        Trace.TraceWarning($"{RtcReadLabel}[{address:x}] <{sizeof(T)}>");
        return T.Zero;
    }

    internal void WriteRegister<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint bits = uint.CreateTruncating(data);
        switch (address & RtcRegisterAddressMask)
        {
            case RtcHighWordAddress:
                if (_writeEnable != 0)
                {
                    _realTimeClock &= ushort.MaxValue;
                    _realTimeClock |= (bits & ushort.MaxValue) << RtcWordBits;
                    _writeEnable = 0;
                }
                break;
            case RtcLowWordAddress:
                if (_writeEnable != 0)
                {
                    _realTimeClock &= RtcHighWordMask;
                    _realTimeClock |= bits & ushort.MaxValue;
                }
                break;
            case RtcWriteEnableAddress:
                _writeEnable = bits & RtcWriteEnableMask;
                break;
            default:
                Trace.TraceWarning($"{RtcWriteLabel}[{address:x}] <{sizeof(T)}> = {bits:x}");
                break;
        }
    }

    internal void AdvanceSecond() => _realTimeClock++;

    internal void Init() => _realTimeClock = GetRtcNow();

    internal void Reset(bool hard)
    {
        if (hard) Init();
    }
}
