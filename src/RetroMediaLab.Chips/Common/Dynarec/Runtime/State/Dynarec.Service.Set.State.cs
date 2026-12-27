using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class ServiceSet
    {
        private readonly object _gate = new();
        private readonly ServiceDefinition[] _definitions;
        private readonly List<SafeHandle> _lifetimes = [];
        private int _references = 1;
        private bool _ownerReleased;
    }
}
