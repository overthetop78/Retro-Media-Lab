using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    [Flags]
    internal enum PendingExit : uint
    {
        None = 0,
        Interrupt = 1u << 0,
        CodeChanged = 1u << 1,
        Stop = 1u << 2,
        Deadline = 1u << 3
    }

    internal enum CallbackResult : uint { Completed, Fault }

    [StructLayout(LayoutKind.Sequential, Size = AllocationConstants.SlotBytes)]
    internal struct Slot
    {
        internal ulong Low;
        internal ulong High;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct ExecutionFrame
    {
        internal void* State;
        internal nuint StateBytes;
        internal Slot* Homes;
        internal nuint HomeBytes;
        internal Slot* Arguments;
        internal nuint ArgumentCapacity;
        internal Slot Result;

        internal nint Entry;
        internal nint ReturnAddress;
        internal nint CurrentLinks;
        internal nint MissLinks;
        internal int MissSlot;
        internal nint HelperTable;
        internal nuint HelperCount;
        internal nint MemorySpaces;
        internal nuint MemorySpaceCount;
        internal nint OwnerHandle;

        internal ulong Pc;
        internal ulong Mode;
        internal ulong Variant;
        internal long RemainingCycles;
        internal ulong ExecutedCycles;
        internal ulong CheckpointPc;
        internal uint CallbackCycles;
        internal uint CallbackLimit;
        internal ulong DynamicCycles;
        internal uint BlockCycles;
        internal uint Pending;
        internal Exit Reason;
        internal int HelperId;
        internal int ArgumentCount;
        internal int AccessId;

        internal uint HostMxcsr;
        internal uint GuestMxcsr;
        internal ulong HostFpcr;
        internal ulong HostFpsr;
        internal ulong GuestFpcr;
        internal ulong GuestFpsr;
        internal ulong SkipGuestFloatingEnvironment;
    }

    internal static class FrameOffsets
    {
        internal static readonly int State = Offset(nameof(ExecutionFrame.State));
        internal static readonly int StateBytes = Offset(nameof(ExecutionFrame.StateBytes));
        internal static readonly int Homes = Offset(nameof(ExecutionFrame.Homes));
        internal static readonly int HomeBytes = Offset(nameof(ExecutionFrame.HomeBytes));
        internal static readonly int Arguments = Offset(nameof(ExecutionFrame.Arguments));
        internal static readonly int ArgumentCapacity = Offset(nameof(ExecutionFrame.ArgumentCapacity));
        internal static readonly int Result = Offset(nameof(ExecutionFrame.Result));
        internal static readonly int Entry = Offset(nameof(ExecutionFrame.Entry));
        internal static readonly int ReturnAddress = Offset(nameof(ExecutionFrame.ReturnAddress));
        internal static readonly int CurrentLinks = Offset(nameof(ExecutionFrame.CurrentLinks));
        internal static readonly int MissLinks = Offset(nameof(ExecutionFrame.MissLinks));
        internal static readonly int MissSlot = Offset(nameof(ExecutionFrame.MissSlot));
        internal static readonly int HelperTable = Offset(nameof(ExecutionFrame.HelperTable));
        internal static readonly int HelperCount = Offset(nameof(ExecutionFrame.HelperCount));
        internal static readonly int MemorySpaces = Offset(nameof(ExecutionFrame.MemorySpaces));
        internal static readonly int MemorySpaceCount = Offset(nameof(ExecutionFrame.MemorySpaceCount));
        internal static readonly int OwnerHandle = Offset(nameof(ExecutionFrame.OwnerHandle));
        internal static readonly int Pc = Offset(nameof(ExecutionFrame.Pc));
        internal static readonly int Mode = Offset(nameof(ExecutionFrame.Mode));
        internal static readonly int Variant = Offset(nameof(ExecutionFrame.Variant));
        internal static readonly int RemainingCycles = Offset(nameof(ExecutionFrame.RemainingCycles));
        internal static readonly int ExecutedCycles = Offset(nameof(ExecutionFrame.ExecutedCycles));
        internal static readonly int CheckpointPc = Offset(nameof(ExecutionFrame.CheckpointPc));
        internal static readonly int CallbackCycles = Offset(nameof(ExecutionFrame.CallbackCycles));
        internal static readonly int CallbackLimit = Offset(nameof(ExecutionFrame.CallbackLimit));
        internal static readonly int DynamicCycles = Offset(nameof(ExecutionFrame.DynamicCycles));
        internal static readonly int BlockCycles = Offset(nameof(ExecutionFrame.BlockCycles));
        internal static readonly int Pending = Offset(nameof(ExecutionFrame.Pending));
        internal static readonly int Reason = Offset(nameof(ExecutionFrame.Reason));
        internal static readonly int HelperId = Offset(nameof(ExecutionFrame.HelperId));
        internal static readonly int ArgumentCount = Offset(nameof(ExecutionFrame.ArgumentCount));
        internal static readonly int AccessId = Offset(nameof(ExecutionFrame.AccessId));
        internal static readonly int HostMxcsr = Offset(nameof(ExecutionFrame.HostMxcsr));
        internal static readonly int GuestMxcsr = Offset(nameof(ExecutionFrame.GuestMxcsr));
        internal static readonly int HostFpcr = Offset(nameof(ExecutionFrame.HostFpcr));
        internal static readonly int HostFpsr = Offset(nameof(ExecutionFrame.HostFpsr));
        internal static readonly int GuestFpcr = Offset(nameof(ExecutionFrame.GuestFpcr));
        internal static readonly int GuestFpsr = Offset(nameof(ExecutionFrame.GuestFpsr));
        internal static readonly int SkipGuestFloatingEnvironment = Offset(nameof(ExecutionFrame.SkipGuestFloatingEnvironment));

        private static int Offset(string field)
            => checked((int)Marshal.OffsetOf<ExecutionFrame>(field));
    }
}
