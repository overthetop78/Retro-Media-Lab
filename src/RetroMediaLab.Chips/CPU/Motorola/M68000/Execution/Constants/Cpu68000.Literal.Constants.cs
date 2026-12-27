#if DEBUG
using System.Reflection;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

internal static partial class Cpu68000LiteralAccess
{
    private static class LiteralConstants
    {
        internal const string SourceGetterName = "get_DebugOriginalInstructionMap";
        internal const byte Nop = 0x00;
        internal const byte LoadToken = 0xd0;
        internal const byte Call = 0x28;
        internal const byte Return = 0x2a;
        internal const int OpcodeBytes = sizeof(byte);
        internal const int MetadataTokenBytes = sizeof(int);
        internal const int FieldTokenOffset = OpcodeBytes;
        internal const int CallInstructionOffset = OpcodeBytes + MetadataTokenBytes;
        internal const int CallTokenOffset = CallInstructionOffset + OpcodeBytes;
        internal const int GetterInstructionBytes = CallTokenOffset + MetadataTokenBytes + OpcodeBytes;
        internal const FieldAttributes RequiredFieldAttributes =
            FieldAttributes.Static | FieldAttributes.InitOnly | FieldAttributes.HasFieldRVA;
        internal const string AccessorPrefix = "LiteralAccess_";
        internal const string IdentifierSeparator = "_";
    }
}
#endif
