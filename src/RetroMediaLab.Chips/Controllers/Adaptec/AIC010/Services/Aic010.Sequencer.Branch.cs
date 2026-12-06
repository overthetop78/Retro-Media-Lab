using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010Sequencer
{
    private void CheckImmediateBranch()
    {
        if (Stopped || !StateIsDocumented || (currentNext & C.BranchMask) == 0
            || ecc.ResetAsserted || ReadGate && EccField) return;
        TryBranch(false);
    }

    private bool TryBranch(bool readEcc)
    {
        var condition = (Aic010SequencerBranch)(currentNext >> C.BranchShift);
        var indexOrSector = index || ecc.SectorBranchEnabled && sector;
        var take = readEcc ? condition switch
        {
            Aic010SequencerBranch.StopOnInputOrEccError or Aic010SequencerBranch.BranchOnInputOrEccError => eccError,
            Aic010SequencerBranch.StopOnIndexOrMismatch or Aic010SequencerBranch.BranchOnIndexOrMismatch => !equal,
            Aic010SequencerBranch.StopOnMismatchOrReadError or Aic010SequencerBranch.BranchOnMismatchOrReadError => !equal || eccError,
            Aic010SequencerBranch.BranchOnCarryOrGoodRead => equal && !eccError,
            _ => false
        } : condition switch
        {
            Aic010SequencerBranch.StopOnInputOrEccError or Aic010SequencerBranch.BranchOnInputOrEccError => input,
            Aic010SequencerBranch.StopOnIndexOrMismatch or Aic010SequencerBranch.BranchOnIndexOrMismatch => indexOrSector,
            Aic010SequencerBranch.StopOnMismatchOrReadError or Aic010SequencerBranch.BranchOnMismatchOrReadError => !equal,
            Aic010SequencerBranch.BranchOnCarryOrGoodRead => carry,
            _ => false
        };
        if (!take) return false;
        branchActive = true;
        Enter((byte)condition <= (byte)Aic010SequencerBranch.StopOnMismatchOrReadError ? C.StopState : branch);
        return true;
    }
}
