namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static class IrErrors
    {
        internal const string Access = "Invalid IR memory access descriptor.";
        internal const string Operation = "Unknown IR operation.";
        internal const string Definition = "IR values must be defined once before use with their declared type.";
        internal const string Result = "IR operation has an invalid result.";
        internal const string Type = "IR operand type, state range or terminal contract is invalid.";
        internal const string Allocation = "Invalid native register or spill-home ownership.";
        internal const string FrameBusy = "The native execution frame is already in use.";
        internal const string CallbackTiming = "A callback advanced cycles outside its declared instruction boundary.";
        internal const string State = "Invalid native guest state storage.";
        internal const string Progress = "An interpreted instruction returned without advancing or stopping.";
        internal const string Capture = "A frontend returned an inconsistent code capture.";
        internal const string Compilation = "Invalid background compilation ownership or lifecycle.";
        internal const string Link = "Invalid native block link or owner thread.";
        internal const string MemoryLayout = "Invalid software fast-memory layout or mapping.";
    }
}
