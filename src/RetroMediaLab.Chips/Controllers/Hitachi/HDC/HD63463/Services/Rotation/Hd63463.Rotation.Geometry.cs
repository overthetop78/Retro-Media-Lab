using C = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using E = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private int SyncBytes => _specification[C.Gap2Parameter] + C.Gap2ExtraBytes;

    private int Gap1Bytes => _specification[C.Gap1Parameter] + C.Gap1ExtraBytes;

    private int PadBytes => (_specification[C.ModeParameter] & E.AddressMarkExcluded) == 0
        ? C.IncludedAddressMarkPadBytes : C.ExcludedAddressMarkPadBytes;

    private int ErrorCodeBytes => (_specification[C.OperationModeParameter] & E.EccMode) == 0
        ? E.CrcBytes : E.FireBytes;

    private int RecordSpanBytes => SyncBytes * C.BufferCount + C.AddressMarkBytes * C.BufferCount
        + C.IdentifierBytes + E.CrcBytes + PadBytes * C.BufferCount + C.DataMarkBytes
        + RecordBytes + ErrorCodeBytes + _specification[C.Gap3Parameter] + C.Gap3ExtraBytes;

    private int PhysicalRecord => _phase == Phase.Formatting ? _sector : _physicalRecord;

    private long DataStartByte => Gap1Bytes + (long)PhysicalRecord * RecordSpanBytes
        + SyncBytes + C.AddressMarkBytes + C.IdentifierBytes + E.CrcBytes + PadBytes
        + SyncBytes + C.AddressMarkBytes + C.DataMarkBytes;
}
