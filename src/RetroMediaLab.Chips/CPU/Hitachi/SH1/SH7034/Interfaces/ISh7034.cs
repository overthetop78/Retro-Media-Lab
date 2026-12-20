using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Interfaces;
public interface ISh7034 : ISh2Bus, IDisposable
{
    bool UseDynarec { get; set; }
    void ConfigureCpu(Sh7034CpuConnections connections);
    void ResetCpu();
    void PowerOnCpu();
    void ExecuteCpu(uint cycles, ISerialDevice serialDevice);
    void SendInterrupt(int vector, int level);
    void ReleaseExecutionResources();
    ushort Iprb { get; }

    bool DmaChannel0TransferActive { get; }

    uint DmaChannel0Destination { get; }

    ushort DmaChannel0WordCount { get; }

    void CompleteDmaChannel0Transfer();
    void Initialize();
    void ExecuteDma(int cycles);
    void RunOnchipCycles(int cycles, ISerialDevice device);
    void SetOutputEnableFallingEdge();
    void SetStart(bool state);
    void AssertTioca(int channel);
    void AssertTiocb(int channel);
}
