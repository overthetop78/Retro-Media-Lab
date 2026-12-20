namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants;

internal static partial class Arm26Constants
{
    public const int ConditionShift = 28;
    public const uint ConditionMask = 0xf0000000;
    private static readonly ushort[] ConditionMaskTable =
    [
        0xf0f0, 0x0f0f, 0xcccc, 0x3333, 0xff00, 0x00ff, 0xaaaa, 0x5555,
        0x0c0c, 0xf3f3, 0xaa55, 0x55aa, 0x0a05, 0xf5fa, 0xffff, 0x0000
    ];
    internal static ushort GetConditionMask(int condition) => ConditionMaskTable[condition];
    public const int InstructionClassShift = 25;
    public const uint InstructionClassMask = 7;
    public const int OperationShift = 21;
    public const uint OperationMask = 15;
    public const int BaseRegisterShift = 16;
    public const int DestinationRegisterShift = 12;
    public const int ShiftRegisterShift = 8;
    public const int RotateShift = 8;
    public const uint RotateMask = 15;
    public const int ImmediateShiftShift = 7;
    public const uint ImmediateShiftMask = 31;
    public const int ShiftTypeShift = 5;
    public const uint ShiftTypeMask = 3;
    public const uint RegisterShift = 0x10;
    public const uint InvalidRegisterShiftMask = 0x90;
    public const uint SetFlags = 0x00100000;
    public const uint Load = 0x00100000;
    public const uint WriteBack = 0x00200000;
    public const uint ByteTransfer = 0x00400000;
    public const uint BlockStatusTransfer = 0x00400000;
    public const uint AddOffset = 0x00800000;
    public const uint PreIndex = 0x01000000;
    public const uint BranchLink = 0x01000000;
    public const uint ImmediateOperand = 0x02000000;
    public const uint TransferOffsetMask = 0xfff;
    public const uint BranchDisplacementMask = 0x00ffffff;
    public const int BranchSignShift = 8;
    public const int BranchScaleShift = 6;
    public const uint InstructionClassData = 0;
    public const uint InstructionClassImmediateData = 1;
    public const uint InstructionClassImmediateTransfer = 2;
    public const uint InstructionClassRegisterTransfer = 3;
    public const uint InstructionClassBlockTransfer = 4;
    public const uint InstructionClassBranch = 5;
    public const uint InstructionClassCoprocessorTransfer = 6;
    public const uint InstructionClassCoprocessor = 7;
    public const uint MultiplyMask = 0x0fc000f0;
    public const uint MultiplyPattern = 0x00000090;
    public const uint MultiplyAccumulate = 0x00200000;
    public const uint SwapMask = 0x0fb00ff0;
    public const uint SwapPattern = 0x01000090;
    public const uint UndefinedTransferMask = 0x02000010;
    public const uint SoftwareInterruptMask = 0x0f000000;
    public const uint SoftwareInterruptPattern = 0x0f000000;
    public const uint EmptyRegisterList = 0x00008000;
    public const int RotateUnit = 2;
    public const int MultiplyBitsPerCycle = 2;
    public const uint MultiplyDigitMask = (1u << MultiplyBitsPerCycle) - 1;
    public const int MultiplyDoubleShift = 1;
    public const int MaximumMultiplyCycles = WordBits / MultiplyBitsPerCycle;
    public const uint CoprocessorRegisterTransferMask = 0x0f000010;
    public const uint CoprocessorRegisterTransferPattern = 0x0e000010;
    public const int CoprocessorNumberShift = 8;
}
