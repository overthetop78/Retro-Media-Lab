namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010Ecc
{
    private readonly uint[] _byteTable = new uint[256];
    private uint _tablePolynomial;
    private bool _byteTableValid;

    private void EnsureByteTable()
    {
        var polynomial = Polynomial;
        if (_byteTableValid && _tablePolynomial == polynomial) return;
        for (var value = 0; value < _byteTable.Length; value++)
        {
            var residue = (uint)value << 24;
            for (var bit = 0; bit < 8; bit++)
                residue = (residue << 1) ^ ((residue & 0x80000000u) != 0 ? polynomial : 0u);
            _byteTable[value] = residue;
        }
        _tablePolynomial = polynomial;
        _byteTableValid = true;
    }

    private uint AdvanceByte32(uint syndrome, byte value)
    {
        if (!_byteTableValid || _tablePolynomial != Polynomial) EnsureByteTable();
        return (syndrome << 8) ^ _byteTable[(byte)((syndrome >> 24) ^ value)];
    }
}
