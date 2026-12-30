namespace RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;

/// <summary>Signaux matériels du MCU. Leur propriétaire réalise les raccordements externes.</summary>
public interface ISm51xPins
{
    byte ReadK();
    bool ReadBA();
    bool ReadB();
    void WriteS(byte value);
    void WriteR(byte value);
    void WriteLcd(int bank, int cell, byte commons);
}
