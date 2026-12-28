namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants;

/// <summary>Format du microprogramme AIC-010 et registres de commande, manuel Rev B.</summary>
internal static class Aic010SequencerConstants
{
    internal const int StateVersion = 1;
    internal const int StateCount = 24;
    internal const int ColumnCount = 4;
    internal const int ColumnStride = 0x20;
    internal const byte RamBase = 0x80;
    internal const byte StateMask = 0x1f;
    internal const byte StopState = 0x1f;
    internal const int NextColumn = 0;
    internal const int ControlColumn = 1;
    internal const int CountColumn = 2;
    internal const int DataColumn = 3;
    internal const int BranchShift = 5;
    internal const byte BranchMask = 0xe0;
    internal const int BitsPerByte = 8;
    internal const int LastBit = BitsPerByte - 1;
    internal const int GateBit = 3;
    internal const int StackLength = 8;
    internal const byte Transfer = 0x01;
    internal const byte Compare = 0x02;
    internal const byte Output = 0x04;
    internal const byte InvalidNrz = 0x08;
    internal const byte Stack = 0x10;
    internal const byte ResetWriteGate = 0x20;
    internal const byte SetReadGate = 0x40;
    internal const byte SetWriteGate = 0x80;
    internal const byte AddressMark = 0x20;
    internal const byte Ecc = 0x40;
    internal const byte EnableBitRing = 0x80;
    internal const byte StatusEqual = 0x01;
    internal const byte StatusLow = 0x02;
    internal const byte StatusEccError = 0x04;
    internal const byte StatusStopped = 0x10;
    internal const byte StatusBranch = 0x20;
    internal const byte StatusTransfer = 0x40;
    internal const byte StatusAddressMark = 0x80;
    internal const byte IndexPast = 0x01;
    internal const byte SectorPast = 0x02;
    internal const byte NrzPast = 0x04;
    internal const byte OperationUnusedHigh = 0x08;
    internal const byte Search = 0x10;
    internal const byte SuppressTransfer = 0x20;
    internal const byte InhibitCarry = 0x80;
    internal const byte OperationWritable = Search | SuppressTransfer | InhibitCarry;
}
