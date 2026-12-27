using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services;

internal sealed partial class Aic010Sequencer
{
    private void CheckImmediateBranch()
    {
        if (!ActiveState || (currentNext & Aic010SequencerConstants.BranchMask) == 0
            || ecc.ResetAsserted || ReadGate && EccField) return;
        TryBranch(false);
    }

    private bool TryBranch(bool readEcc)
    {
        var condition = (Aic010SequencerBranch)(currentNext >> Aic010SequencerConstants.BranchShift);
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
            Aic010SequencerBranch.StopOnIndexOrMismatch or Aic010SequencerBranch.BranchOnIndexOrMismatch => index || ecc.SectorBranchEnabled && sector,
            Aic010SequencerBranch.StopOnMismatchOrReadError or Aic010SequencerBranch.BranchOnMismatchOrReadError => !equal,
            Aic010SequencerBranch.BranchOnCarryOrGoodRead => carry,
            _ => false
        };
        if (!take) return false;
        branchActive = true;
        Enter((byte)condition <= (byte)Aic010SequencerBranch.StopOnMismatchOrReadError ? Aic010SequencerConstants.StopState : branch);
        return true;
    }
}
