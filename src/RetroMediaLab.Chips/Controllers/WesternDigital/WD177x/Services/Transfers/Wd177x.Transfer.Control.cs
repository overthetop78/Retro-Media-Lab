using Phase = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums.Wd177xPhase;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

public sealed partial class Wd177x
{
    private void BeginDataCommand()
    {
        if (CommandWrites && _writeProtected) { Complete(Wd177xConstants.WriteProtected); return; }
        var command = _command & Wd177xConstants.CommandMask;
        if (command == Wd177xConstants.ReadTrackCommand) { _phase = Phase.WaitReadTrack; return; }
        if (command == Wd177xConstants.WriteTrackCommand)
        {
            _phase = Phase.WriteTrackPrime;
            RequestWriteData();
            _timer = ByteClocks * Wd177xConstants.WriteTrackPrimeBytes;
            return;
        }
        StartSearch();
    }

    private void StartSearch()
    {
        _phase = Phase.SearchId;
        _searchIndexes = 0;
        _reader.Reset();
    }
    private void FinishSector()
    {
        _writer.SetGate(false);
        PublishDriveSignals();
        if ((_command & Wd177xConstants.MultiSectorFlag) != 0)
        {
            _sector = unchecked((byte)(_sector + 1));
            StartSearch();
        }
        else Complete();
    }
}
