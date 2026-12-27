using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000FormatSequencerConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatSequencerConstants;
using Acb4000FieldConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;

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
        var controller = aic;
        controller.SequencerTryWriteProgram((byte)(Aic010MicroprogramLayout.AddressBase + Acb4000FormatSequencerConstants.IdEccState), Acb4000FormatSequencerConstants.IdContinuationState);
        controller.SequencerTryWriteProgram((byte)(Aic010MicroprogramLayout.AddressBase + Acb4000FormatSequencerConstants.DataEccState), Acb4000FormatSequencerConstants.DataContinuation);
        controller.SequencerTryWriteProgram((byte)(Aic010MicroprogramLayout.AddressBase + Acb4000FormatSequencerConstants.TailGapState), Acb4000FormatSequencerConstants.TailContinuation);
        controller.SequencerTryWriteProgram((byte)(Aic010MicroprogramLayout.AddressBase + Aic010MicroprogramLayout.ColumnStride + Acb4000FormatSequencerConstants.DataState), Acb4000FormatSequencerConstants.DataControl);
        controller.SequencerTryWriteProgram((byte)(Aic010MicroprogramLayout.AddressBase + Aic010MicroprogramLayout.CountColumn * Aic010MicroprogramLayout.ColumnStride + Acb4000FormatSequencerConstants.GapState), Acb4000FormatSequencerConstants.GapCount);
        controller.SequencerTryWriteProgram((byte)(Aic010MicroprogramLayout.AddressBase + Aic010MicroprogramLayout.DataColumn * Aic010MicroprogramLayout.ColumnStride + Acb4000FormatSequencerConstants.DataState), fill);
        ProgramNativeId();
        controller.SequencerWriteOperation((byte)Aic010OperationControl.SuppressTransfer);
        controller.SequencerWriteBranch(Acb4000FormatSequencerConstants.GapState);
        controller.SequencerStart(Acb4000FormatSequencerConstants.WaitForIndexState);
    }

    private void ProgramNativeId()
    {
        var entry = map[slot];
        var defective = entry == Acb4000FormatConstants.DefectiveSlot;
        if (defective) defectCount++;
        var lowFlags = slot < parameterFlagCount ? parameterFlags[slot] : defectCount;
        var flags = (byte)(lowFlags | ((entry & Acb4000FormatConstants.LastLogicalSectorMask) != 0 ? Acb4000FieldConstants.LastSectorMask : 0));
        var address = firstAddress + (uint)(entry & Acb4000FormatConstants.LogicalSectorMask);
        if (defective) address |= Acb4000FieldConstants.DefectiveAddressMask;
        for (var index = 0; index < Acb4000FieldConstants.AddressByteCount; index++)
            aic.SequencerTryWriteProgram((byte)(Aic010MicroprogramLayout.AddressBase + Aic010MicroprogramLayout.DataColumn * Aic010MicroprogramLayout.ColumnStride + index),
                (byte)(address >> ((Acb4000FieldConstants.AddressByteCount - 1 - index) * Acb4000ErrorCheckConstants.BitsPerByte)));
        aic.SequencerTryWriteProgram((byte)(Aic010MicroprogramLayout.AddressBase + Aic010MicroprogramLayout.DataColumn * Aic010MicroprogramLayout.ColumnStride + Acb4000FieldConstants.AddressByteCount), flags);
    }

    /// <summary>La cellule retournee reste soumise a WG ; INDEX peut fermer WG entre CLOCK et DATA.</summary>
    public bool ClockCell(bool index)
    {
        if (Complete || phase == Acb4000FormatChannelPhase.Idle) return false;
        var clockBit = output.BeginCell(out var data);
        var controller = aic;
        controller.SequencerSetIndex(index);
        if (phase == Acb4000FormatChannelPhase.WaitForIndex && controller.SequencerState == Acb4000FormatSequencerConstants.GapState)
        {
            // Firmware 14B7 changes the branch register after the initial INDEX.
            // Subsequent DATA fields pass through state 12's two postamble bytes.
            controller.SequencerWriteBranch(Acb4000FormatSequencerConstants.PostDataState);
            phase = Acb4000FormatChannelPhase.Gap;
        }
        if (!clockBit)
        {
            output.CloseInactiveGate();
            return data;
        }
        var cell = output.ClockBit(out var started, out _);
        if (nativeData && controller.SequencerState != Acb4000FormatSequencerConstants.DataState)
        {
            nativeData = false;
            if (++slot == slots) controller.SequencerWriteBranch(Acb4000FormatSequencerConstants.TailState);
            else ProgramNativeId();
        }
        if (controller.SequencerState == Acb4000FormatSequencerConstants.DataState) nativeData = true;
        if (started && controller.SequencerStopped)
        {
            output.EndOutput();
            phase = Acb4000FormatChannelPhase.Complete;
            return false;
        }
        if (started) phase = Acb4000FormatChannelPhase.Gap;
        return cell;
    }
}
