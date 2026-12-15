namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public interface ISmpcBus
{
    void SetMasterCpuRunning(bool running);
    void SetSecondaryCpuRunning(bool running);
    void SetSoundCpuRunning(bool running);
    void SetCdBlockRunning(bool running);
    void RequestSystemReset();
    void RequestClockChange(bool highDotClock);
    void RequestMasterNmi();
    void RequestSystemManagerInterrupt();
    void ReadPeripheralPort(int port, Span<byte> destination, out int length);
    void CompletePeripheralCollection();
    SmpcPortData Port1 { get; }
    SmpcPortData Port2 { get; }
}
