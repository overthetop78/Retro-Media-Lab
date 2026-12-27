using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void CollectIdentifier()
    {
        if (Image is not { } image) { Finish(Hd63463Constants.NotReady); return; }
        // A sector container can retain recorded identifiers. Block images,
        // split records and combined records expose only canonical geometry.
        // DATA integrity is deliberately not interpreted as an ID CRC error.
        var cylinder = _cylinder;
        var head = _head;
        var number = _sector;
        if (image.SectorSize == RecordBytes)
        {
            var sectors = _identifierTrackSectors;

            if (sectors is null || (uint)_sector >= (uint)sectors.Count)
            {
                Finish(Hd63463Constants.DataError);
                return;
            }

            var recorded = ReadSector(image, sectors[_sector]);
            if (_command == Command.FindId && recorded.HeaderIntegrityValid == false)
            {
                _sector = (_sector + 1) % _identifierSectors;
                ScheduleIdentifier();
                return;
            }
            cylinder = recorded.Cylinder;
            head = recorded.Head;
            number = recorded.Number;
            if (cylinder is < ushort.MinValue or > ushort.MaxValue
                || head is < byte.MinValue or > byte.MaxValue
                || number is < byte.MinValue or > byte.MaxValue)
            { Finish(Hd63463Constants.DataError); return; }
        }
        var offset = _identifierIndex * Hd63463Constants.IdentifierBytes;
        var identifier = _buffers[offset / Hd63463Constants.BufferBytes].AsSpan(offset % Hd63463Constants.BufferBytes, Hd63463Constants.IdentifierBytes);
        BinaryPrimitives.WriteUInt16BigEndian(identifier, (ushort)cylinder);
        identifier[Hd63463Constants.ParameterWordBytes] = (byte)head;
        identifier[Hd63463Constants.ParameterWordBytes + 1] = (byte)number;
        _driveSignals?.Invoke(_unit)?.Seek(_cylinder, _head, _sector);
        _identifierIndex++;
        _searchTimeout = 0;
        _remaining--;
        _parameters[Hd63463Constants.IdentifierCountParameter] = (byte)_remaining;
        _sector = (_sector + 1) % _identifierSectors;
        if (_remaining != 0)
        {
            StartSearchTimeout();
            ScheduleIdentifier();
            return;
        }
        if (!DmaMode) { Finish(); return; }
        _phase = Phase.ReadIdentifierBuffer;
        SetDrq(true);
    }
}
