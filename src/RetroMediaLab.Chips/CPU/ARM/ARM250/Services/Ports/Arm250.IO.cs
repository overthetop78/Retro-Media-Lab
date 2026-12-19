using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Port = RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Io;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{
    bool Port.Irq => _ioc.Irq;
    bool Port.Fiq => _ioc.Fiq;
    byte Port.StatusA => _ioc.StatusA;
    byte Port.StatusB => _ioc.StatusB;
    byte Port.StatusFiq => _ioc.StatusFiq;
    bool Port.KeyboardReceiveBusy => _ioc.KeyboardReceiveBusy;
    byte Port.ControlOutput => _ioc.ControlOutput;
    Action<byte>? Port.ControlWritten { get => _ioc.ControlWritten; set => _ioc.ControlWritten = value; }
    Action<byte>? Port.KeyboardTransmitted { get => _ioc.KeyboardTransmitted; set => _ioc.KeyboardTransmitted = value; }
    Action<int>? Port.BaudTransitions { get => _ioc.BaudTransitions; set => _ioc.BaudTransitions = value; }
    void Port.Reset(bool cold) => _ioc.Reset(cold);
    void Port.SetControlInputs(byte pins) => _ioc.SetControlInputs(pins);
    void Port.SetFallingInput(bool high) => _ioc.SetFallingInput(high);
    void Port.SetFlyback(bool high) => _ioc.SetFlyback(high);
    void Port.SetIrqA(byte mask, bool active) => _ioc.SetIrqA(mask, active);
    void Port.SetIrqB(byte mask, bool active) => _ioc.SetIrqB(mask, active);
    void Port.SetFiq(byte mask, bool active) => _ioc.SetFiq(mask, active);
    byte Port.Read(uint address) => _ioc.Read(address);
    void Port.Write(uint address, byte value) => _ioc.Write(address, value);
    bool Port.ReceiveKeyboardByte(byte value) => _ioc.ReceiveKeyboardByte(value);
    void Port.Advance(int ticks) => _ioc.Advance(ticks);
    byte[] Port.SaveContext() => _ioc.SaveContext();
    bool Port.CanLoadContext(ReadOnlySpan<byte> state) => _ioc.CanLoadContext(state);
    void Port.LoadContext(ReadOnlySpan<byte> state) => _ioc.LoadContext(state);
}
