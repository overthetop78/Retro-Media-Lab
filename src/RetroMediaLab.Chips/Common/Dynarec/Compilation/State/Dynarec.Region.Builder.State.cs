using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class RegionBuilder
    {
        private sealed class BlockBuilder
        {
            internal readonly List<Phi> Phis = [];
            internal readonly List<IrInstruction> Instructions = [];
            internal Terminal? Terminal;
        }

        private readonly TranslationIdentity _identity;
        private readonly TranslationLocation _location;
        private readonly int _stateBytes;
        private readonly StateField[] _fields;
        private readonly List<BlockBuilder> _blocks = [];
        private readonly List<DataType> _types = [];
        private readonly List<MemoryAccess> _accesses = [];
        private readonly List<ExitMap> _exits = [];
        private readonly List<CodeDependency> _dependencies = [];
        private readonly List<ServiceCallSite> _calls = [];
        private readonly List<RegionEntry> _entries = [];
        private int _current = Limits.NoIndex;
        private bool _finished;
    }
}
