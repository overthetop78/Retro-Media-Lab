namespace RetroMediaLab.Chips.CPU.Sharp.SM5A.Interfaces;

/// <summary>Broches externes du MCU ; leur propriétaire assure les raccordements matériels.</summary>
public interface ISm5APins
{
    byte ReadK();
    bool ReadBA();
    bool ReadB();
    void WriteR(byte value);
    void WriteLcd(int groupAndCommon, byte segments);
}
