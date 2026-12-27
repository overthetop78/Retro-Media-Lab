using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Hd63463ErrorCodeConstants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int SyncBytes => _specification[Hd63463Constants.Gap2Parameter] + Hd63463Constants.Gap2ExtraBytes;

    private int Gap1Bytes => _specification[Hd63463Constants.Gap1Parameter] + Hd63463Constants.Gap1ExtraBytes;

    private int PadBytes => (_specification[Hd63463Constants.ModeParameter] & Hd63463ErrorCodeConstants.AddressMarkExcluded) == 0
        ? Hd63463Constants.IncludedAddressMarkPadBytes : Hd63463Constants.ExcludedAddressMarkPadBytes;

    private int ErrorCodeBytes => (_specification[Hd63463Constants.OperationModeParameter] & Hd63463ErrorCodeConstants.EccMode) == 0
        ? Hd63463ErrorCodeConstants.CrcBytes : Hd63463ErrorCodeConstants.FireBytes;

    private int RecordSpanBytes => SyncBytes * Hd63463Constants.IdentifierAndDataFieldCount + Hd63463Constants.AddressMarkBytes * Hd63463Constants.IdentifierAndDataFieldCount
        + Hd63463Constants.IdentifierBytes + Hd63463ErrorCodeConstants.CrcBytes + PadBytes * Hd63463Constants.IdentifierAndDataFieldCount + Hd63463Constants.DataMarkBytes
        + RecordBytes + ErrorCodeBytes + _specification[Hd63463Constants.Gap3Parameter] + Hd63463Constants.Gap3ExtraBytes;

    private int PhysicalRecord => _phase == Phase.Formatting ? _sector : _physicalRecord;

    private long DataStartByte => Gap1Bytes + (long)PhysicalRecord * RecordSpanBytes
        + SyncBytes + Hd63463Constants.AddressMarkBytes + Hd63463Constants.IdentifierBytes + Hd63463ErrorCodeConstants.CrcBytes + PadBytes
        + SyncBytes + Hd63463Constants.AddressMarkBytes + Hd63463Constants.DataMarkBytes;
}
