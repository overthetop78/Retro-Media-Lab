using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;
namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;
internal sealed class Acb4000SequencerBus(Aic300 buffer) : IAic010SequencerBus
{
    public byte ReadBuffer() => buffer.ReadBuffer();
    public void WriteBuffer(byte value) => buffer.WriteBuffer(value);
    public void ConfigureClockedTransfers(bool enabled) => buffer.ConfigureClockedTransfers(enabled);
    public void RequestBufferRead() => buffer.RequestBufferRead();
    public bool TryCompleteBufferRead(out byte value) => buffer.TryCompleteBufferRead(out value);
    public void RequestBufferWrite(byte value) => buffer.RequestBufferWrite(value);
    public bool TryCompleteBufferWrite() => buffer.TryCompleteBufferWrite();
    public void CancelBufferTransfers() => buffer.CancelBufferTransfers();
}
