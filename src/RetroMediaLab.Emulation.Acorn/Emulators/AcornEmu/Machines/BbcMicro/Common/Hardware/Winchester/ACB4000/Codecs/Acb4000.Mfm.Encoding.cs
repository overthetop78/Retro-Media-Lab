using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Contracts;
using Acb4000MfmConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000MfmConstants;
using Acb4000FieldConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants.Acb4000FieldConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

/// <summary>Codage du canal horloge/données ; aucune piste ni image de fichier n'est possédée.</summary>
public static class Acb4000MfmEncoding
{
    public static ushort Encode(byte value, ref bool previousDataBit)
    {
        var data = ((value | value << Acb4000MfmConstants.NibbleBits) & Acb4000MfmConstants.PackedNibblesMask);
        data = (data | data << Aic250MfmFormat.CellsPerBit) & Acb4000MfmConstants.PackedPairsMask;
        data = (data | data << 1) & Acb4000MfmConstants.DataCellsMask;
        var encoded = data | ClockCells(data, previousDataBit);
        previousDataBit = (value & 1) != 0;
        return (ushort)encoded;
    }

    public static byte Decode(ushort encoded, ref bool previousDataBit, out bool clockValid)
    {
        var data = encoded & Acb4000MfmConstants.DataCellsMask;
        clockValid = (encoded & Acb4000MfmConstants.ClockCellsMask) == ClockCells(data, previousDataBit);
        previousDataBit = (data & 1) != 0;
        data = (data | data >> 1) & Acb4000MfmConstants.PackedPairsMask;
        data = (data | data >> Aic250MfmFormat.CellsPerBit) & Acb4000MfmConstants.PackedNibblesMask;
        return (byte)((data | data >> Acb4000MfmConstants.NibbleBits) & Acb4000MfmConstants.ByteMask);
    }

    private static int ClockCells(int data, bool previous) =>
        ~(data << 1 | data >> 1 | (previous ? Acb4000MfmConstants.PreviousDataClockMask : 0)) & Acb4000MfmConstants.ClockCellsMask;

    public static void WriteField(ReadOnlySpan<byte> field, Span<ushort> destination, ref bool previousDataBit)
    {
        if (field.IsEmpty || field[0] != Acb4000FieldConstants.SyncByte || destination.Length < field.Length) throw new ArgumentException(nameof(field));
        destination[0] = Aic250MfmFormat.MissingClockA1;
        previousDataBit = (Acb4000FieldConstants.SyncByte & 1) != 0;
        for (var index = 1; index < field.Length; index++) destination[index] = Encode(field[index], ref previousDataBit);
    }
}
