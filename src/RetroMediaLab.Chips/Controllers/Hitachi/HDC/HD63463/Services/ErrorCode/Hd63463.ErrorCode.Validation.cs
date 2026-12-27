using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Hd63463ErrorCodeConstants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463ErrorCodeConstants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Codes = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Functions.Hd63463ErrorCodeFunctions;
using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Common.Interfaces;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private bool CheckRecordedData(IDiskSector sector, int sectorSize, int buffer, bool storeInBuffer)
    {
        var code = sector.RecordedErrorCheckCode.Span;
        if (code.IsEmpty) return true;
        var data = sector.Data.Span;
        if (data.Length != RecordBytes || sectorSize != RecordBytes)
        { Finish(Hd63463Constants.DataError); return false; }
        var prefix = sector.RecordedDataPrefix.Span;
        if ((_specification[Hd63463Constants.ModeParameter] & Hd63463ErrorCodeConstants.AddressMarkExcluded) != 0 && !prefix.IsEmpty)
            prefix = prefix[Hd63463Constants.AddressMarkBytes..];
        var mode = _specification[Hd63463Constants.OperationModeParameter];
        if ((mode & Hd63463ErrorCodeConstants.EccMode) == 0)
        {
            if (code.Length != Hd63463ErrorCodeConstants.CrcBytes) { Finish(Hd63463Constants.DataError); return false; }
            var polynomial = (mode & Hd63463ErrorCodeConstants.CrcPolynomialSelect) != 0 ? Hd63463ErrorCodeConstants.CcittPolynomial : Hd63463ErrorCodeConstants.AlternateCrcPolynomial;
            var initial = (mode & Hd63463ErrorCodeConstants.CrcInitialOnes) != 0 ? ushort.MaxValue : (ushort)0;
            if (Codes.Crc(prefix, data, polynomial, initial) != BinaryPrimitives.ReadUInt16BigEndian(code))
            { Finish(Hd63463Constants.DataError); return false; }
            return true;
        }
        if (code.Length != Hd63463ErrorCodeConstants.FireBytes) { Finish(Hd63463ErrorCodeConstants.Uncorrectable); return false; }
        var syndrome = Codes.Fire(prefix, data) ^ BinaryPrimitives.ReadUInt32BigEndian(code);
        if (syndrome == 0) return true;
        _lastEccAvailable = true;
        _lastEccSyndrome = syndrome;
        _lastEccLength = RecordBytes;
        if ((mode & Hd63463Constants.AutomaticCorrection) != 0 && _command != Command.ReadErroneousData)
        {
            if (!Codes.Locate(syndrome, RecordBytes, out var address, out var pattern))
            { Finish(Hd63463ErrorCodeConstants.Uncorrectable); return false; }
            if (storeInBuffer)
                for (var index = 0; index < Hd63463ErrorCodeConstants.PatternBytes; index++)
                    _buffers[buffer][address + index] ^= (byte)(pattern >> ((Hd63463ErrorCodeConstants.PatternBytes - 1 - index) * Hd63463Constants.ByteBits));
            _readFieldStatus = Hd63463ErrorCodeConstants.Corrected;
        }
        else
        {
            // The host receives the erroneous DATA before requesting CKE. A
            // provisional correctable status does not promise CKE will succeed.
            _readFieldStatus = Hd63463ErrorCodeConstants.HostCorrection;
        }
        return true;
    }
}
