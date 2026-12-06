using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatSequencerConstants;
using F = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using L = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using S = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

public sealed partial class Acb4000FormatChannel
{
    private readonly Aic010 aic;
    private readonly Acb4000WriteWiring output;
    private bool nativeData;

    internal Acb4000FormatChannel(Aic010 aic, Acb4000WriteWiring output)
    {
        this.aic = aic;
        this.output = output;
        output.WriteGateChanged += _ => PublishWriteGate();
    }

    private void ResetNativeOutput()
    {
        nativeData = false;
        output.Reset();
        PublishWriteGate();
    }

    private void BeginNativeTrack(byte fill)
    {
        ResetNativeOutput();
        var sequencer = aic.Sequencer;
        sequencer.TryWriteProgram((byte)(S.RamBase + C.IdEccState), C.IdContinuationState);
        sequencer.TryWriteProgram((byte)(S.RamBase + C.DataEccState), C.DataContinuation);
        sequencer.TryWriteProgram((byte)(S.RamBase + C.TailGapState), C.TailContinuation);
        sequencer.TryWriteProgram((byte)(S.RamBase + S.ColumnStride + C.DataState), C.DataControl);
        sequencer.TryWriteProgram((byte)(S.RamBase + S.CountColumn * S.ColumnStride + C.GapState), C.GapCount);
        sequencer.TryWriteProgram((byte)(S.RamBase + S.DataColumn * S.ColumnStride + C.DataState), fill);
        ProgramNativeId();
        sequencer.WriteOperation(S.SuppressTransfer);
        sequencer.WriteBranch(C.GapState);
        sequencer.Start(C.WaitForIndexState);
    }

    private void ProgramNativeId()
    {
        var entry = map[slot];
        var defective = entry == L.DefectiveSlot;
        if (defective) defectCount++;
        var lowFlags = slot < parameterFlagCount ? parameterFlags[slot] : defectCount;
        var flags = (byte)(lowFlags | ((entry & L.LastLogicalSectorMask) != 0 ? F.LastSectorMask : 0));
        var address = firstAddress + (uint)(entry & L.LogicalSectorMask);
        if (defective) address |= F.DefectiveAddressMask;
        for (var index = 0; index < F.AddressByteCount; index++)
            aic.Sequencer.TryWriteProgram((byte)(S.RamBase + S.DataColumn * S.ColumnStride + index),
                (byte)(address >> ((F.AddressByteCount - 1 - index) * S.BitsPerByte)));
        aic.Sequencer.TryWriteProgram((byte)(S.RamBase + S.DataColumn * S.ColumnStride + F.AddressByteCount), flags);
    }

    /// <summary>La cellule retournee reste soumise a WG ; INDEX peut fermer WG entre CLOCK et DATA.</summary>
    public bool ClockCell(bool index)
    {
        if (Complete || phase == Acb4000FormatChannelPhase.Idle) return false;
        var clockBit = output.BeginCell(out var data);
        var sequencer = aic.Sequencer;
        sequencer.SetIndex(index);
        if (phase == Acb4000FormatChannelPhase.WaitForIndex && sequencer.State == C.GapState)
        {
            // Firmware 14B7 changes the branch register after the initial INDEX.
            // Subsequent DATA fields pass through state 12's two postamble bytes.
            sequencer.WriteBranch(C.PostDataState);
            phase = Acb4000FormatChannelPhase.Gap;
        }
        if (!clockBit)
        {
            output.CloseInactiveGate();
            return data;
        }
        var cell = output.ClockBit(out var started, out _);
        if (nativeData && sequencer.State != C.DataState)
        {
            nativeData = false;
            if (++slot == slots) sequencer.WriteBranch(C.TailState);
            else ProgramNativeId();
        }
        if (sequencer.State == C.DataState) nativeData = true;
        if (started && sequencer.Stopped)
        {
            output.EndOutput();
            phase = Acb4000FormatChannelPhase.Complete;
            return false;
        }
        if (started) phase = Acb4000FormatChannelPhase.Gap;
        return cell;
    }
}
