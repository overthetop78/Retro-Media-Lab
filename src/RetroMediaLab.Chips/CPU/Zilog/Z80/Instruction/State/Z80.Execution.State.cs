using System.Runtime.InteropServices;
using Layout = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants;
using Word = RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction.Z80InstructionCompilationConstants.Word;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Instruction;

// Seuls les registres font partie du contexte transférable. Les champs suivants
// décrivent la reprise de l'exécution sur le processeur qui les possède.
[StructLayout(LayoutKind.Explicit, Size = Layout.StateBytes)]
internal struct CpuZ80ExecutionState
{
    [FieldOffset(0)] internal CpuZ80State Registers;
    [FieldOffset((int)Word.EffectiveAddress * sizeof(uint))] internal int EffectiveAddress;
    [FieldOffset((int)Word.LastFetch * sizeof(uint))] internal uint LastFetch;
    [FieldOffset((int)Word.Continuation * sizeof(uint))] internal uint Continuation;
    [FieldOffset((int)Word.OpcodePage * sizeof(uint))] internal uint OpcodePage;
    [FieldOffset((int)Word.Opcode * sizeof(uint))] internal uint Opcode;
    [FieldOffset((int)Word.WindowReady * sizeof(uint))] internal uint WindowReady;
    [FieldOffset((int)Word.Target * sizeof(uint))] internal uint Target;
    [FieldOffset(Layout.ModeOffset)] internal ulong Mode;
    [FieldOffset(Layout.VariantOffset)] internal ulong Variant;
#if RML_DYNAREC_COUNTERS
    [FieldOffset(Layout.NativeInstructionsOffset)] internal ulong CompletedInstructions;
#endif
}
