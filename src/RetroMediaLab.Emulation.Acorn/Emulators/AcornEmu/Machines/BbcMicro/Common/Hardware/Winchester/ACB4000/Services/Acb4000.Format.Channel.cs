using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using C = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatChannelConstants;
using F = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;
using L = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FormatConstants;
using M = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000MfmConstants;
using P = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000ParameterConstants;
using R = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000PhysicalParameterConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Sortie FORMAT du séquenceur : une cellule par horloge fournie, aucun accès à une image.</summary>
public sealed partial class Acb4000FormatChannel
{
    private readonly byte[] map = new byte[L.SmallBlockInterleavedSectors];
    private readonly byte[] parameterFlags = new byte[R.FlagCount];
    private int parameterFlagCount;
    private Acb4000FormatChannelPhase phase;
    private int slots;
    private int slot;
    private int cellsLeft;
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

    public bool WriteGate => nativeGate;
    public bool WaitingForIndex => phase == Acb4000FormatChannelPhase.WaitForIndex;
    public bool Complete => phase == Acb4000FormatChannelPhase.Complete;

    /// <summary>Prend une copie de la carte de slots établie par le contrôleur ; les entrées restent empruntées.</summary>
    public void BeginTrack(ReadOnlySpan<byte> physicalMap, uint firstLogicalAddress, int blockSize,
        bool sequential, byte fill, byte precedingDefects = 0, ReadOnlySpan<byte> physicalParameters = default)
    {
        Validate(physicalMap, firstLogicalAddress, blockSize, precedingDefects);
        if (!physicalParameters.IsEmpty)
        {
            if (physicalParameters.Length != R.FlagCount || physicalMap.Length < R.FlagCount
                || firstLogicalAddress != 0 || precedingDefects != 0)
                throw new ArgumentException(nameof(physicalParameters));
            for (var index = 0; index < R.FlagCount; index++)
                if (physicalParameters[index] > R.FlagMask || physicalMap[index] == L.DefectiveSlot)
                    throw new ArgumentException(nameof(physicalParameters));
        }
        physicalParameters.CopyTo(parameterFlags);
        parameterFlagCount = physicalParameters.Length;
        physicalMap.CopyTo(map);
        slots = physicalMap.Length;
        firstAddress = firstLogicalAddress;
        defectCount = precedingDefects;
        slot = cellsLeft = 0;
        phase = Acb4000FormatChannelPhase.WaitForIndex;
        BeginNativeTrack(fill);
        PublishWriteGate();
    }

    /// <summary>Le bit retourné est valable seulement lorsque WriteGate est actif après cet appel.</summary>
    /// <remarks>INDEX ne termine l'écriture qu'au remplissage final, comme l'état 16 du séquenceur.</remarks>
    public bool ClockCell(bool index) => ClockNativeCell(index);

    public void Reset()
    {
        phase = Acb4000FormatChannelPhase.Idle;
        slots = slot = cellsLeft = 0;
        parameterFlagCount = 0;
        firstAddress = defectCount = 0;
        ResetNativeOutput();
        PublishWriteGate();
    }







    private static void Validate(ReadOnlySpan<byte> physicalMap, uint firstAddress, int blockSize, byte precedingDefects)
    {
        if (blockSize is not (P.MinimumBlockSize or P.MediumBlockSize or P.MaximumBlockSize))
            throw new ArgumentOutOfRangeException(nameof(blockSize));
        if (physicalMap.IsEmpty || physicalMap.Length > L.SmallBlockInterleavedSectors)
            throw new ArgumentOutOfRangeException(nameof(physicalMap));
        var defects = 0;
        var count = 0;
        var last = -1;
        ulong used = 0;
        foreach (var entry in physicalMap)
        {
            if (entry == L.DefectiveSlot) { defects++; continue; }
            var logical = entry & L.LogicalSectorMask;
            if ((entry & L.DefectiveSlot) != 0 || logical >= physicalMap.Length || (used & (1UL << logical)) != 0)
                throw new ArgumentException(nameof(physicalMap));
            if ((entry & L.LastLogicalSectorMask) != 0)
            {
                if (last != -1) throw new ArgumentException(nameof(physicalMap));
                last = logical;
            }
            used |= 1UL << logical;
            count++;
        }
        if (count == 0 || last != count - 1 || used != (1UL << count) - 1)
            throw new ArgumentException(nameof(physicalMap));
        if (precedingDefects + defects > F.DefectCountMask)
            throw new ArgumentOutOfRangeException(nameof(precedingDefects));
        if (firstAddress > F.LogicalAddressMask || firstAddress + (uint)count - 1 > F.LogicalAddressMask)
            throw new ArgumentOutOfRangeException(nameof(firstAddress));
    }
}
