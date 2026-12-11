namespace RetroMediaLab.Chips.Common.Diagnostics;

public enum ChipError
{
    InvalidConfiguration,
    InvalidRegister,
    InvalidDmaAddress,
    FifoOverflow,
    InvalidContext,
    BufferTooSmall,
    OperationInProgress,
    UnsupportedFormat,
    CrcMismatch
}
