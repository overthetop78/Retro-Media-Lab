using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    /// <summary>Les paramètres utilisent l'octet de poids fort avant l'octet de poids faible.</summary>
    public void WriteParameter(ushort value)
    {
        if (_testMode) return;
        if (_phase == Phase.OpenWriteBuffer)
        {
            WriteBufferWord(value);
            return;
        }
        if ((_status & (Hd63463Constants.Busy | Hd63463Constants.ParameterReject)) != 0
            || _phase == Phase.OpenReadBuffer
            || _parameterWrite > Hd63463Constants.ParameterBytes - Hd63463Constants.ParameterWordBytes)
        {
            _status |= Hd63463Constants.ParameterReject;
            return;
        }
        BinaryPrimitives.WriteUInt16BigEndian(_parameters.AsSpan(_parameterWrite), value);
        _parameterWrite += Hd63463Constants.ParameterWordBytes;
        if (_parameterWrite == Hd63463Constants.ParameterBytes) _status |= Hd63463Constants.ParameterReject;
    }
}
