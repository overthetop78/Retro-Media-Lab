
namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces;
/// <summary>Accès matériel au bloc, emprunté à son composant propriétaire ; aucune instance ni liaison inter-puces possédée.</summary>
public interface IArm250Io
{
    bool Irq { get; }

    bool Fiq { get; }

    byte StatusA { get; }

    byte StatusB { get; }

    byte StatusFiq { get; }

    bool KeyboardReceiveBusy { get; }

    byte ControlOutput { get; }

    Action<byte>? ControlWritten { get; set; }

    Action<byte>? KeyboardTransmitted { get; set; }

    Action<int>? BaudTransitions { get; set; }

    void Reset(bool cold);
    void SetControlInputs(byte pins);
    void SetFallingInput(bool high);
    void SetFlyback(bool high);
    void SetIrqA(byte mask, bool active);
    void SetIrqB(byte mask, bool active);
    void SetFiq(byte mask, bool active);
    byte Read(uint address);
    void Write(uint address, byte value);
    bool ReceiveKeyboardByte(byte value);
    void Advance(int ticks);
    byte[] SaveContext();
    bool CanLoadContext(ReadOnlySpan<byte> state);
    void LoadContext(ReadOnlySpan<byte> state);
}
