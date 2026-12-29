namespace RetroMediaLab.Chips.Video.Mitsubishi.M58741P.Interfaces;

/// <summary>DRAM externe empruntée, fournie par le raccordement matériel.</summary>
public interface IM58741PMemory
{
    byte ReadVideoByte(int address);
    void WriteVideoByte(int address, byte value);
}
