using Hd63463Constants = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Constants.Hd63463Constants;
using Command = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Command;
using Phase = RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Enums.Hd63463Phase;

namespace RetroMediaLab.Chips.Controllers.Hitachi.HDC.HD63463.Services;

public sealed partial class Hd63463
{
    private void ExecuteCommand(int length)
    {
        switch (_command)
        {
            case Command.Test:
                if (length != 0) { Finish(Hd63463Constants.InvalidParameter); break; }
                if (_initialized) { Finish(Hd63463Constants.TestAfterSpecify); break; }
                _phase = Phase.EnteringTest;
                _status |= Hd63463Constants.Busy;
                _delay = ControllerCycles(Hd63463Constants.TestCycles);
                break;
            case Command.Specify:
                Specify(length);
                break;
            case Command.OpenBufferRead:
            case Command.OpenBufferWrite:
            case Command.BufferToMemory:
            case Command.MemoryToBuffer:
                BeginBufferAccess(length);
                break;
            case Command.CheckEcc:
                CheckEcc(length);
                break;
            case Command.CheckDrive:
                CheckDrive(length);
                break;
            case Command.Polling:
                BeginPolling(length);
                break;
            case Command.DisablePolling:
                DisablePolling();
                break;
            case Command.Recalibrate:
            case Command.Seek:
                BeginSeek(length);
                break;
            case Command.ReadId:
            case Command.FindId:
                BeginIdentifierRead(length);
                break;
            case Command.WriteFormat:
                BeginFormat(length);
                break;
            case Command.ReadData:
            case Command.ReadErroneousData:
            case Command.WriteData:
            case Command.CheckData:
            case Command.CompareData:
                BeginTransfer(length);
                break;
            default:
                // Les autres commandes seront raccordées après confrontation au manuel complet.
                // Le contrôleur n'est pas encore enregistré dans les modèles utilisables.
                Finish(Hd63463Constants.InvalidCommand);
                break;
        }
    }
}
