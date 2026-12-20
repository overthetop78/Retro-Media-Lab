namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;

internal enum ArmCondition : uint
{
    Equal,
    NotEqual,
    CarrySet,
    CarryClear,
    Negative,
    Positive,
    Overflow,
    NoOverflow,
    Higher,
    LowerOrSame,
    GreaterOrEqual,
    LessThan,
    GreaterThan,
    LessOrEqual,
    Always,
    Never
}
