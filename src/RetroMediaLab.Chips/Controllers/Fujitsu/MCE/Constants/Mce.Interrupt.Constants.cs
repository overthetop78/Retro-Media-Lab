namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;

public sealed partial class Mce
{
    private const int MainCpuInterruptLevel = 2;
    private const byte MainCpuInterruptRequestMask = 1;
    private const int InterruptPriorityShift = 1;
    private const byte MainCpuInterruptPendingMask = 1 << MainCpuInterruptLevel;
    private const uint MainCpuInterruptWordRequestMask = (uint)MainCpuInterruptRequestMask << RegisterByteBits;
    private const uint MainInterruptPollingSyncMask = ~7u;
    private const int MainInterruptEnableMirrorShift = 5;
    private const byte MainInterruptEnableStatusClearMask = unchecked((byte)~(MainCpuInterruptPendingMask << MainInterruptEnableMirrorShift));
    private const byte GraphicsInterruptClearMask = unchecked((byte)~GraphicsInterruptMask);
    private const byte TimerInterruptMask = 1 << 3;
}
