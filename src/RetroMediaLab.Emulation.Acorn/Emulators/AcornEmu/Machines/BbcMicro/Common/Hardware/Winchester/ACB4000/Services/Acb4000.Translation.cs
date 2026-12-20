using System.Buffers.Binary;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000Constants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000Constants;
using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using Acb4000TranslateConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000TranslateConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000
{
    private bool _translating;
    private bool _translationIndexLevel;
    private bool _translationIndexSeen;
    private uint _translationOrdinal;
    private IAcb4000Storage? _translationDrive;

    private void BeginTranslation()
    {
        if (_command[Acb4000Constants.ShortCountOffset] != 0) { Complete(Acb4000Constants.BadArgument); return; }
        if (!AddressAvailable()) { Complete(Acb4000Constants.IllegalAddress, true); return; }
        _translating = true;
        _translationIndexSeen = false;
        _translationOrdinal = 0;
        _translationDrive = Drive;
        BeginPositioning((long)_address * BlockSize, Acb4000PositioningPurpose.Read);
    }

    private void TranslationIndex(bool asserted)
    {
        var rising = asserted && !_translationIndexLevel;
        _translationIndexLevel = asserted;
        if (!_translating || _stage != Acb4000Stage.Read || !rising) return;
        AcceptTranslationIndex();
    }

    private void BeginTranslationRead()
    {
        BeginIndexSearch();
        // Firmware 15BF polls the level, including INDEX already asserted at entry.
        if (_translationIndexLevel) AcceptTranslationIndex();
    }

    private void AcceptTranslationIndex()
    {
        _translationIndexSeen = true;
        BeginFirstFieldSearch();
        _translationOrdinal = 0;
        _readChannel.Reset();
        _readChannel.BeginIdRead();
    }

    private bool CheckTranslationDrive()
    {
        if (ReferenceEquals(Drive, _translationDrive) && _driveReady[Unit]) return true;
        Complete(Acb4000Constants.NotReady);
        return false;
    }

    private void TranslatePhysicalId(uint ordinal)
    {
        var overhead = _sequentialLayout[Unit] ? Acb4000FormatConstants.SequentialRecordOverhead : Acb4000FormatConstants.InterleavedRecordOverhead;
        var position = checked(Acb4000TranslateConstants.FirstRecordBytePosition + ordinal * (uint)(BlockSize + overhead));
        // The OEM descriptor packs a 24-bit cylinder and an 8-bit head before the 32-bit byte position.
        BinaryPrimitives.WriteUInt32BigEndian(_buffer,
            checked(((uint)_driveCylinder[Unit] << Acb4000FormatConstants.CylinderHeadShift) | (uint)SelectedHead));
        BinaryPrimitives.WriteUInt32BigEndian(_buffer.AsSpan(Acb4000FormatConstants.DefectBytePositionOffset), position);
        Reply(Acb4000FormatConstants.DefectEntryLength);
    }
}
