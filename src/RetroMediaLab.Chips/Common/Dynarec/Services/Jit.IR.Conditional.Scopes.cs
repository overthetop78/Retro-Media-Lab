namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    // Used only while verifying a block; no allocation during native execution.
    private sealed class ConditionalScopes
    {
        private readonly int[] _definitions;
        private readonly List<int> _parents = [-1];
        private int _current;

        internal ConditionalScopes(int valueCount)
        {
            _definitions = new int[valueCount];
            Array.Fill(_definitions, -1);
        }

        internal bool IsRoot => _current == 0;

        internal void Enter()
        {
            int child = _parents.Count;
            _parents.Add(_current);
            _current = child;
        }

        internal void Leave()
        {
            if (IsRoot) throw new ArgumentException(IrErrors.Definition);
            _current = _parents[_current];
        }

        internal void Define(int id) => _definitions[id] = _current;

        internal bool CanUse(int id)
        {
            int definition = _definitions[id];
            for (int scope = _current; scope >= 0; scope = _parents[scope])
                if (scope == definition) return true;
            return false;
        }
    }
}
