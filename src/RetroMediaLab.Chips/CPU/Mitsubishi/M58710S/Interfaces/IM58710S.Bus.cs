namespace RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Interfaces;

/// <summary>Bus emprunté du processeur ; les décodages mémoire et les périphériques restent externes.</summary>
public interface IM58710SBus
{
    byte ReadMemory(ushort address);
    void WriteMemory(ushort address, byte value);
    byte ReadPort(byte port);
    void WritePort(byte port, byte value);
}
