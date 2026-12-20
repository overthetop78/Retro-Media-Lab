using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using Acb4000FieldConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using Acb4000FormatConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using Acb4000ParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;
using Acb4000PhysicalParameterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PhysicalParameterConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Sortie FORMAT du séquenceur : une cellule par horloge fournie, aucun accès à une image.</summary>
public sealed partial class Acb4000FormatChannel
{
    private readonly byte[] map = new byte[Acb4000FormatConstants.SmallBlockInterleavedSectors];
    private readonly byte[] parameterFlags = new byte[Acb4000PhysicalParameterConstants.FlagCount];
    private int parameterFlagCount;
    private Acb4000FormatChannelPhase phase;
    private int slots;
    private int slot;
    private uint firstAddress;
    private byte defectCount;
    private bool publishedGate;
    public event Action<bool>? WriteGateChanged;

    private void PublishWriteGate()
    {
        var gate = WriteGate;
        if (publishedGate == gate) return;
        publishedGate = gate;
        WriteGateChanged?.Invoke(gate);
    }

    public bool WriteGate => phase is not (Acb4000FormatChannelPhase.Idle or Acb4000FormatChannelPhase.Complete) && output.WriteGate;
    public bool WaitingForIndex => phase == Acb4000FormatChannelPhase.WaitForIndex;
    public bool Complete => phase == Acb4000FormatChannelPhase.Complete;

    /// <summary>Prend une copie de la carte de slots établie par le contrôleur ; les entrées restent empruntées.</summary>
    public void BeginTrack(ReadOnlySpan<byte> physicalMap, uint firstLogicalAddress, int blockSize,
        byte fill, byte precedingDefects = 0, ReadOnlySpan<byte> physicalParameters = default)
    {
        Validate(physicalMap, firstLogicalAddress, blockSize, precedingDefects);
        if (!physicalParameters.IsEmpty)
        {
            if (physicalParameters.Length != Acb4000PhysicalParameterConstants.FlagCount || physicalMap.Length < Acb4000PhysicalParameterConstants.FlagCount
                || firstLogicalAddress != 0 || precedingDefects != 0)
                throw new ArgumentException(nameof(physicalParameters));
            for (var index = 0; index < Acb4000PhysicalParameterConstants.FlagCount; index++)
                if (physicalParameters[index] > Acb4000PhysicalParameterConstants.FlagMask || physicalMap[index] == Acb4000FormatConstants.DefectiveSlot)
                    throw new ArgumentException(nameof(physicalParameters));
        }
        physicalParameters.CopyTo(parameterFlags);
        parameterFlagCount = physicalParameters.Length;
        physicalMap.CopyTo(map);
        slots = physicalMap.Length;
        firstAddress = firstLogicalAddress;
        defectCount = precedingDefects;
        slot = 0;
        phase = Acb4000FormatChannelPhase.WaitForIndex;
        BeginNativeTrack(fill);
        PublishWriteGate();
    }

    public void Reset()
    {
        phase = Acb4000FormatChannelPhase.Idle;
        slots = slot = 0;
        parameterFlagCount = 0;
        firstAddress = defectCount = 0;
        ResetNativeOutput();
        PublishWriteGate();
    }

    private static void Validate(ReadOnlySpan<byte> physicalMap, uint firstAddress, int blockSize, byte precedingDefects)
    {
        if (blockSize is not (Acb4000ParameterConstants.MinimumBlockSize or Acb4000ParameterConstants.MediumBlockSize or Acb4000ParameterConstants.MaximumBlockSize))
            throw new ArgumentOutOfRangeException(nameof(blockSize));
        if (physicalMap.IsEmpty || physicalMap.Length > Acb4000FormatConstants.SmallBlockInterleavedSectors)
            throw new ArgumentOutOfRangeException(nameof(physicalMap));
        var defects = 0;
        var count = 0;
        var last = -1;
        ulong used = 0;
        foreach (var entry in physicalMap)
        {
            if (entry == Acb4000FormatConstants.DefectiveSlot) { defects++; continue; }
            var logical = entry & Acb4000FormatConstants.LogicalSectorMask;
            if ((entry & Acb4000FormatConstants.DefectiveSlot) != 0 || logical >= physicalMap.Length || (used & (1UL << logical)) != 0)
                throw new ArgumentException(nameof(physicalMap));
            if ((entry & Acb4000FormatConstants.LastLogicalSectorMask) != 0)
            {
                if (last != -1) throw new ArgumentException(nameof(physicalMap));
                last = logical;
            }
            used |= 1UL << logical;
            count++;
        }
        if (count == 0 || last != count - 1 || used != (1UL << count) - 1)
            throw new ArgumentException(nameof(physicalMap));
        if (precedingDefects + defects > Acb4000FieldConstants.DefectCountMask)
            throw new ArgumentOutOfRangeException(nameof(precedingDefects));
        if (firstAddress > Acb4000FieldConstants.LogicalAddressMask || firstAddress + (uint)count - 1 > Acb4000FieldConstants.LogicalAddressMask)
            throw new ArgumentOutOfRangeException(nameof(firstAddress));
    }
}
