using System.ComponentModel;
using System.Numerics;
using RetroMediaLab.Chips.Common.Dynarec;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using D = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26DynarecConstants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

// Les fragments sont indépendants du CPU invité et de l'adresse/du bus.
// Chaque utilisateur conserve ses fragments jusqu'à sa libération.
// Aucune page publiée n'est réécrite. L'exécution ne prend aucun verrou.
internal static partial class Arm26NativeCompiler
{
    private readonly record struct DataInstruction(ArmDataOperation Operation,
        int Left, int Right, int Destination, bool Immediate, uint Value);

    private static readonly object Gate = new();
    private sealed class Fragment(Native.ExecutableMemory memory)
    {
        internal readonly Native.ExecutableMemory Memory = memory;
        internal int Users;
    }

    private static readonly Dictionary<uint, Fragment> Code = [];
    private static bool _unavailable;

    // Un CPU, comme son pipeline et ses registres, est utilisé par un seul
    // propriétaire à la fois. Dispose ne doit pas concurrencer son Step.
    internal sealed class Lease : IDisposable
    {
        internal readonly HashSet<uint> Instructions = [];
        private bool _disposed;

        ~Lease() => Release();

        internal void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);

        public void Dispose()
        {
            try { Release(); }
            finally { GC.SuppressFinalize(this); }
        }

        private void Release()
        {
            lock (Gate)
            {
                if (_disposed) return;
                _disposed = true;
                foreach (var instruction in Instructions)
                {
                    var fragment = Code[instruction];
                    if (--fragment.Users != 0) continue;
                    Code.Remove(instruction);
                    fragment.Memory.Dispose();
                }
                Instructions.Clear();
            }
        }
    }

    internal static nint GetOrCompile(uint instruction, Lease lease)
    {
        if (!TryDecode(instruction, out var data)) return 0;
        lock (Gate)
        {
            lease.ThrowIfDisposed();
            if (Code.TryGetValue(instruction, out var previous))
            {
                if (lease.Instructions.Add(instruction)) previous.Users++;
                return previous.Memory.Address;
            }
            if (_unavailable || Code.Count >= D.MaximumCompiledInstructions) return 0;
            Native.ExecutableMemory? memory = null;
            try
            {
                var bytes = Native.Platform.Architecture switch
                {
                    Native.Architecture.X86 => EmitX86(data),
                    Native.Architecture.X64 => EmitX64(data),
                    Native.Architecture.Arm64 => EmitArm64(data),
                    _ => throw new PlatformNotSupportedException()
                };
                memory = Native.ExecutableMemory.Allocate(bytes.Length);
                memory.Write(0, bytes);
                memory.Publish();
                var address = memory.Address;
                var fragment = new Fragment(memory);
                Code.Add(instruction, fragment);
                try
                {
                    lease.Instructions.Add(instruction);
                    fragment.Users = 1;
                }
                catch
                {
                    Code.Remove(instruction);
                    throw;
                }
                memory = null;
                return address;
            }
            catch (Exception exception) when (exception is PlatformNotSupportedException or
                Win32Exception or DllNotFoundException or EntryPointNotFoundException)
            {
                _unavailable = true;
                return 0;
            }
            finally
            {
                memory?.Dispose();
            }
        }
    }

    private static bool TryDecode(uint instruction, out DataInstruction data)
    {
        data = default;
        var kind = (instruction >> C.InstructionClassShift) & C.InstructionClassMask;
        if (kind is not (C.InstructionClassData or C.InstructionClassImmediateData) ||
            (instruction & C.SetFlags) != 0) return false;
        var operation = (ArmDataOperation)((instruction >> C.OperationShift) & C.OperationMask);
        if (operation is not (ArmDataOperation.And or ArmDataOperation.ExclusiveOr or
            ArmDataOperation.Subtract or ArmDataOperation.ReverseSubtract or ArmDataOperation.Add or
            ArmDataOperation.Or or ArmDataOperation.Move or ArmDataOperation.BitClear or ArmDataOperation.MoveNot))
            return false;
        var left = (int)((instruction >> C.BaseRegisterShift) & C.RegisterMask);
        var right = (int)(instruction & C.RegisterMask);
        var destination = (int)((instruction >> C.DestinationRegisterShift) & C.RegisterMask);
        var immediate = kind == C.InstructionClassImmediateData;
        if (destination == C.ProgramCounter || left == C.ProgramCounter ||
            (!immediate && (right == C.ProgramCounter || (instruction & D.UnshiftedRegisterMask) != 0)))
            return false;
        var value = immediate ? BitOperations.RotateRight(instruction & C.ByteMask,
            (int)((instruction >> C.RotateShift) & C.RotateMask) * C.RotateUnit) : 0;
        data = new(operation, left, right, destination, immediate, value);
        return true;
    }
}
