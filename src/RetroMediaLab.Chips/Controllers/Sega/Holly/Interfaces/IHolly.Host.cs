namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public interface IHollyHost : IHollyMemory, IHollyInterrupt, IHollyClock
{
    IHollyCpuDma Dma { get; }
    bool HasSecondaryInterruptBank { get; }
    void RequestReset();
    void Verify(bool condition);
    void Fail(string message);
    void InitializeSystemPorts();
    void ResetSystemPorts(bool hard);
    void TerminateSystemPorts();
    void BindSoundInterrupt(Action<bool>? callback);
    void BindExternalInterrupts(Action<HollyInterruptId, bool, bool>? callback, Action? inputLatch, Action? vblankOut);
    void SynchronizeExternalInterrupts();
}
