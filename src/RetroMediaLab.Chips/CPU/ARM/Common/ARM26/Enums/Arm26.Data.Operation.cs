namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;

public enum ArmDataOperation : uint
{
    And,
    ExclusiveOr,
    Subtract,
    ReverseSubtract,
    Add,
    AddCarry,
    SubtractCarry,
    ReverseSubtractCarry,
    Test,
    TestEqual,
    Compare,
    CompareNegative,
    Or,
    Move,
    BitClear,
    MoveNot
}
