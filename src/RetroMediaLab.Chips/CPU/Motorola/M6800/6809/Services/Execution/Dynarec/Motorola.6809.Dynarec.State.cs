using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private uint[]? _portable6809Words;
    private Cpu6809NativeConstants.Stage _portable6809Stage;
    private byte _portable6809Opcode;
    private int _portable6809Page;
    private byte _portable6809Post;
    private bool _portable6809ReplayPost;
    private int _portable6809Prefixes;
    private ushort _portable6809Basis;
    private long _portable6809Start;

    private uint[] Portable6809Words
        => _portable6809Words ??= GC.AllocateArray<uint>((int)Cpu6809NativeConstants.Word.Count, pinned: true);

    private ulong Portable6809Mode
    {
        get
        {
            ulong mode = (uint)_portable6809Stage
                | (_freeRun ? 1UL << Cpu6809NativeConstants.FreeRunKeyShift : 0UL);
            if (_portable6809Stage is not (Cpu6809NativeConstants.Stage.Boundary or Cpu6809NativeConstants.Stage.FetchOpcode))
                mode |= (ulong)_portable6809Opcode << Cpu6809NativeConstants.OpcodeKeyShift
                    | (ulong)(uint)_portable6809Page << Cpu6809NativeConstants.PageKeyShift;
            if (_portable6809Stage is Cpu6809NativeConstants.Stage.Indexed or Cpu6809NativeConstants.Stage.Stack
                or Cpu6809NativeConstants.Stage.Transfer or Cpu6809NativeConstants.Stage.InterruptReturn)
                mode |= (ulong)_portable6809Post << Cpu6809NativeConstants.PostKeyShift;
            return mode;
        }
    }

    private Dynarec.TranslationLocation ExportPortable6809()
    {
        uint[] words = Portable6809Words;
        words[(int)Cpu6809NativeConstants.Word.A] = A;
        words[(int)Cpu6809NativeConstants.Word.B] = B;
        words[(int)Cpu6809NativeConstants.Word.Dp] = DP;
        words[(int)Cpu6809NativeConstants.Word.Cc] = CC;
        words[(int)Cpu6809NativeConstants.Word.X] = X;
        words[(int)Cpu6809NativeConstants.Word.Y] = Y;
        words[(int)Cpu6809NativeConstants.Word.U] = U;
        words[(int)Cpu6809NativeConstants.Word.S] = S;
        words[(int)Cpu6809NativeConstants.Word.Pc] = PC;
        words[(int)Cpu6809NativeConstants.Word.WordResult] = _wordResult;
        words[(int)Cpu6809NativeConstants.Word.ImmediateStoreFlags] = _immediateStoreFlags;
        words[(int)Cpu6809NativeConstants.Word.PendingPage] = (uint)_pendingPage;
        words[(int)Cpu6809NativeConstants.Word.IndexedCycles] = (uint)_indexedCycles;
        words[(int)Cpu6809NativeConstants.Word.Sync] = _sync ? 1u : 0u;
        words[(int)Cpu6809NativeConstants.Word.Cwai] = _cwai ? 1u : 0u;
        words[(int)Cpu6809NativeConstants.Word.FreeRun] = _freeRun ? 1u : 0u;
        words[(int)Cpu6809NativeConstants.Word.StackInitialized] = _stackInitialized ? 1u : 0u;
        words[(int)Cpu6809NativeConstants.Word.Continuation] = (uint)_portable6809Stage;
        words[(int)Cpu6809NativeConstants.Word.Opcode] = _portable6809Opcode;
        words[(int)Cpu6809NativeConstants.Word.Page] = (uint)_portable6809Page;
        words[(int)Cpu6809NativeConstants.Word.Post] = _portable6809Post;
        words[(int)Cpu6809NativeConstants.Word.Prefixes] = (uint)_portable6809Prefixes;
        words[(int)Cpu6809NativeConstants.Word.Basis] = _portable6809Basis;
        ulong start = unchecked((ulong)_portable6809Start);
        words[(int)Cpu6809NativeConstants.Word.StartProcessorLow] = (uint)start;
        words[(int)Cpu6809NativeConstants.Word.StartProcessorHigh] = (uint)(start >> Cpu6809NativeConstants.StateWordBits);
        ulong mode = Portable6809Mode;
        words[(int)Cpu6809NativeConstants.Word.ModeLow] = (uint)mode;
        words[(int)Cpu6809NativeConstants.Word.ModeHigh] = (uint)(mode >> Cpu6809NativeConstants.StateWordBits);
        words[(int)Cpu6809NativeConstants.Word.VariantLow] = 0;
        words[(int)Cpu6809NativeConstants.Word.VariantHigh] = 0;
        // A continuation fetches live bytes. PC is guest state, not a specialization.
        return new(mode & Cpu6809NativeConstants.WordMask,
            mode & ~(ulong)Cpu6809NativeConstants.WordMask, 0, 0);
    }

    private void ImportPortable6809()
    {
        uint[] words = Portable6809Words;
        A = (byte)words[(int)Cpu6809NativeConstants.Word.A];
        B = (byte)words[(int)Cpu6809NativeConstants.Word.B];
        DP = (byte)words[(int)Cpu6809NativeConstants.Word.Dp];
        CC = (byte)words[(int)Cpu6809NativeConstants.Word.Cc];
        X = (ushort)words[(int)Cpu6809NativeConstants.Word.X];
        Y = (ushort)words[(int)Cpu6809NativeConstants.Word.Y];
        U = (ushort)words[(int)Cpu6809NativeConstants.Word.U];
        S = (ushort)words[(int)Cpu6809NativeConstants.Word.S];
        PC = (ushort)words[(int)Cpu6809NativeConstants.Word.Pc];
        _wordResult = (ushort)words[(int)Cpu6809NativeConstants.Word.WordResult];
        _immediateStoreFlags = (byte)words[(int)Cpu6809NativeConstants.Word.ImmediateStoreFlags];
        _pendingPage = (int)words[(int)Cpu6809NativeConstants.Word.PendingPage];
        _indexedCycles = (int)words[(int)Cpu6809NativeConstants.Word.IndexedCycles];
        _sync = words[(int)Cpu6809NativeConstants.Word.Sync] != 0;
        _cwai = words[(int)Cpu6809NativeConstants.Word.Cwai] != 0;
        _freeRun = words[(int)Cpu6809NativeConstants.Word.FreeRun] != 0;
        _stackInitialized = words[(int)Cpu6809NativeConstants.Word.StackInitialized] != 0;
        _portable6809Stage = (Cpu6809NativeConstants.Stage)words[(int)Cpu6809NativeConstants.Word.Continuation];
        _portable6809Opcode = (byte)words[(int)Cpu6809NativeConstants.Word.Opcode];
        _portable6809Page = (int)words[(int)Cpu6809NativeConstants.Word.Page];
        _portable6809Post = (byte)words[(int)Cpu6809NativeConstants.Word.Post];
        _portable6809Prefixes = (int)words[(int)Cpu6809NativeConstants.Word.Prefixes];
        _portable6809Basis = (ushort)words[(int)Cpu6809NativeConstants.Word.Basis];
        _portable6809Start = unchecked((long)(words[(int)Cpu6809NativeConstants.Word.StartProcessorLow]
            | ((ulong)words[(int)Cpu6809NativeConstants.Word.StartProcessorHigh] << Cpu6809NativeConstants.StateWordBits)));
    }

    private void AbandonPortable6809Continuation()
        => _portable6809Stage = Cpu6809NativeConstants.Stage.Boundary;
}
