using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private void ExecuteCommand()
    {
        switch (_command)
        {
            case AtaCommand.Identify:
                if (!ValidImage()) { Finish(C.AbortError); break; }
                Identify();
                SendBuffer(C.SectorBytes, dataOnly: true);
                break;
            case AtaCommand.ReadBuffer:
                SendBuffer(C.SectorBytes, dataOnly: true);
                break;
            case AtaCommand.WriteBuffer:
                _dataOnly = true;
                ReceiveBuffer(C.SectorBytes, interrupt: false);
                break;
            case AtaCommand.ReadSectors:
            case AtaCommand.ReadSectorsNoRetry:
                PrepareRead();
                break;
            case AtaCommand.WriteSectors:
            case AtaCommand.WriteSectorsNoRetry:
                PrepareWrite();
                break;
            case AtaCommand.ReadMultiple:
            case AtaCommand.WriteMultiple:
                if (Current.Multiple == 0) { Finish(C.AbortError); break; }
                if (_command == AtaCommand.ReadMultiple) PrepareRead();
                else PrepareWrite();
                break;
            case AtaCommand.VerifySectors:
            case AtaCommand.VerifySectorsNoRetry:
                VerifySector();
                break;
            case AtaCommand.SetMultiple:
                var count = Current.Count;
                var valid = count <= C.MaximumMultiple && (count & (count - 1)) == 0;
                Current.Multiple = valid ? count : 0;
                Finish(valid ? (byte)0 : C.AbortError);
                break;
            case AtaCommand.InitializeParameters:
                Current.Sectors = Current.Count;
                Current.Heads = (Current.Head & C.HeadMask) + 1;
                Finish();
                break;
            case AtaCommand.SetFeatures:
                SetFeatures();
                break;
            case AtaCommand.Recalibrate:
                Current.Signals?.SetMotor(true);
                Current.Signals?.Seek(0, Current.Head & C.HeadMask);
                if (Current.Track != 0) Current.Seeks++;
                Current.Track = 0;
                Finish();
                break;
            case AtaCommand.Seek:
                if (!TryAddress(out var block)) { Finish(C.IdNotFound); break; }
                Position(block, writing: false);
                Finish();
                break;
            case AtaCommand.Diagnostic:
                foreach (var drive in _drives)
                {
                    ResetRegisters(drive);
                    drive.Status = C.IdleStatus;
                }
                _unit = 0;
                _phase = AtaPhase.Idle;
                Current.Interrupt = true;
                UpdateInterrupt();
                break;
            default:
                Finish(C.AbortError);
                break;
        }
    }
}
