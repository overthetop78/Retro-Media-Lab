using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using Wd177xConstants = RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants.Wd177xConstants;

namespace RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

internal sealed partial class Wd177xReadChannel
{
    internal void Tick(bool readData)
    {
        var edge = readData && !_previousReadData;
        _previousReadData = readData;
        if (edge)
        {
            _pulse = true;
            if (!_sampling)
            {
                _sampling = true;
                _sampleCountdown = CellClocks / Wd177xConstants.HalfCellDivisor;
                return;
            }
            // Un raccord d'écriture peut déphaser les cellules déjà établies. Garder
            // les fronts de frontière sans correction bloque alors le séparateur
            // dans la mauvaise phase. Les ramener progressivement vers le centre,
            // sans ajouter/supprimer immédiatement une cellule sur un seul front.
            var quarter = CellClocks / Wd177xConstants.QuarterCellDivisor;
            if (_sampleCountdown >= quarter && _sampleCountdown <= CellClocks - quarter)
                _sampleCountdown = CellClocks / Wd177xConstants.HalfCellDivisor;
            else if (_sampleCountdown < quarter) _sampleCountdown++;
            else _sampleCountdown--;
        }
        if (!_sampling || --_sampleCountdown != 0) return;
        ShiftCell(_pulse);
        _pulse = false;
        _sampleCountdown = CellClocks;
    }

    /// <summary>Prochain front CLK utile avec RD maintenu ; les fronts RD restent fournis par le raccordement.</summary>
    internal int ClocksUntilWork(bool readData) => readData && !_previousReadData
        ? 1 : _sampling ? _sampleCountdown : int.MaxValue;

    /// <summary>Intervalle strictement antérieur au prochain échantillon et sans front montant RD.</summary>
    internal void AdvanceQuiet(bool readData, int clocks)
    {
        _previousReadData = readData;
        if (_sampling) _sampleCountdown -= clocks;
    }
}
