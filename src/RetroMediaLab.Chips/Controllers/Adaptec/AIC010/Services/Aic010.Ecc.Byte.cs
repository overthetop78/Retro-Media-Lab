using RetroMediaLab.Chips.Common.Checksums;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010EccConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010Ecc
{
    private readonly uint[] _byteTable = new uint[1 << C.BitsPerByte];
    private uint _tablePolynomial;
    private bool _byteTableValid;

    private void EnsureByteTable()
    {
        var polynomial = Polynomial;
        if (_byteTableValid && _tablePolynomial == polynomial) return;
        Crc32Msb.FillTable(_byteTable, polynomial);
        _tablePolynomial = polynomial;
        _byteTableValid = true;
    }
}
