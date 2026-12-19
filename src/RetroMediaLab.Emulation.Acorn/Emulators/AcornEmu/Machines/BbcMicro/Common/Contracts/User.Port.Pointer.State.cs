namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Contracts;

internal sealed record UserPortMotionState(long Start, long Duration, long Total, long Emitted, long Remaining);
internal sealed record UserPortPointerState(int Version, byte XMask, byte YMask, byte LeftMask,
    byte MiddleMask, byte RightMask, UserPortMotionState X, UserPortMotionState Y, long LastInputTime,
    long SampleCycles, bool HasInputTime, bool PhaseX, bool PhaseY, byte PortB, long Time);
