using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

/// <summary>Registre série du 765 : WCLK est fourni par la carte, WDATA reste non
/// précompensé. Les demandes de présélection PS et leur décalage externe sont distincts.</summary>
internal sealed partial class Upd765WriteChannel
{
    internal long NextEventClocks
    {
        get
        {
            if (!_outputPending && !_fallPending) return long.MaxValue;
            var next = _outputPending ? _outputAt : _fallAt;
            if (_fallPending) next = Math.Min(next, _fallAt);
            return Math.Max(1, (long)(next - _halfClocks + Upd765Constants.HalfClocksPerClock - 1) / Upd765Constants.HalfClocksPerClock);
        }
    }

    internal void Advance(int clocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(clocks);
        AdvanceHalfClocks((long)clocks * Upd765Constants.HalfClocksPerClock);
    }

    internal void AdvanceHalfClocks(long halfClocks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(halfClocks);
        var target = _halfClocks + (ulong)halfClocks;
        while (_outputPending || _fallPending)
        {
            uint generation = _generation;
            var next = _outputPending ? _outputAt : _fallAt;
            if (_fallPending) next = Math.Min(next, _fallAt);
            if (next > target) break;
            _halfClocks = next;
            if (_outputPending && _outputAt == next)
            {
                _outputPending = false;
                SetWriteEnable(true);
                if (generation != _generation) return;
                if (_gate) SetWriteData(_outputBit);
                if (generation != _generation) return;
            }
            if (_fallPending && _fallAt == next)
            {
                _fallPending = false;
                SetWriteData(false);
                if (generation != _generation) return;
                if (_wordComplete && _gate)
                {
                    _wordComplete = false;
                    WordCompleted?.Invoke();
                    if (generation != _generation) return;
                }
            }
        }
        _halfClocks = target;
    }
}
