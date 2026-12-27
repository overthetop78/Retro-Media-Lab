using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private sealed class DynarecException : Exception, IDynarecDiagnostic
    {
        private readonly IReadOnlyList<object?> _arguments;
        internal ErrorDefinition Definition { get; }
        internal ErrorCode Code => Definition.Code;
        public string DiagnosticId => Definition.Id;
        public string LocalizationKey => Definition.LocalizationKey;
        public IReadOnlyList<object?> Arguments => _arguments;

        internal DynarecException(ErrorDefinition definition, Exception? inner,
            params object?[] arguments)
            : base(definition.Id, inner)
        {
            Definition = definition;
            _arguments = Array.AsReadOnly((object?[])arguments.Clone());
        }
    }
}
