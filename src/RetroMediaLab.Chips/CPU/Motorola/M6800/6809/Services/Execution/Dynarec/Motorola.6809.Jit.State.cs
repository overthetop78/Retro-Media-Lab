using N = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private uint[]? _portable6809Words;
    private N.Stage _portable6809Stage;
    private byte _portable6809Opcode;
    private int _portable6809Page;
    private byte _portable6809Post;
    private bool _portable6809ReplayPost;
    private int _portable6809Prefixes;
    private ushort _portable6809Basis;
    private long _portable6809Start;

    private uint[] Portable6809Words
        => _portable6809Words ??= GC.AllocateArray<uint>((int)N.Word.Count, pinned: true);

    private ulong Portable6809Mode
    {
        get
        {
            ulong mode = (uint)_portable6809Stage
                | (_freeRun ? 1UL << N.FreeRunKeyShift : 0UL);
            if (_portable6809Stage is not (N.Stage.Boundary or N.Stage.FetchOpcode))
                mode |= (ulong)_portable6809Opcode << N.OpcodeKeyShift
                    | (ulong)(uint)_portable6809Page << N.PageKeyShift;
            if (_portable6809Stage is N.Stage.Indexed or N.Stage.Stack
                or N.Stage.Transfer or N.Stage.InterruptReturn)
                mode |= (ulong)_portable6809Post << N.PostKeyShift;
            return mode;
        }
    }

    private J.Key ExportPortable6809()
    {
        uint[] words = Portable6809Words;
        words[(int)N.Word.A] = A;
        words[(int)N.Word.B] = B;
        words[(int)N.Word.Dp] = DP;
        words[(int)N.Word.Cc] = CC;
        words[(int)N.Word.X] = X;
        words[(int)N.Word.Y] = Y;
        words[(int)N.Word.U] = U;
        words[(int)N.Word.S] = S;
        words[(int)N.Word.Pc] = PC;
        words[(int)N.Word.WordResult] = _wordResult;
        words[(int)N.Word.ImmediateStoreFlags] = _immediateStoreFlags;
        words[(int)N.Word.PendingPage] = (uint)_pendingPage;
        words[(int)N.Word.IndexedCycles] = (uint)_indexedCycles;
        words[(int)N.Word.Sync] = _sync ? 1u : 0u;
        words[(int)N.Word.Cwai] = _cwai ? 1u : 0u;
        words[(int)N.Word.FreeRun] = _freeRun ? 1u : 0u;
        words[(int)N.Word.StackInitialized] = _stackInitialized ? 1u : 0u;
        words[(int)N.Word.Continuation] = (uint)_portable6809Stage;
        words[(int)N.Word.Opcode] = _portable6809Opcode;
        words[(int)N.Word.Page] = (uint)_portable6809Page;
        words[(int)N.Word.Post] = _portable6809Post;
        words[(int)N.Word.Prefixes] = (uint)_portable6809Prefixes;
        words[(int)N.Word.Basis] = _portable6809Basis;
        ulong start = unchecked((ulong)_portable6809Start);
        words[(int)N.Word.StartProcessorLow] = (uint)start;
        words[(int)N.Word.StartProcessorHigh] = (uint)(start >> N.StateWordBits);
        ulong mode = Portable6809Mode;
        words[(int)N.Word.ModeLow] = (uint)mode;
        words[(int)N.Word.ModeHigh] = (uint)(mode >> N.StateWordBits);
        words[(int)N.Word.VariantLow] = 0;
        words[(int)N.Word.VariantHigh] = 0;
        return new(PC, mode, 0);
    }

    private void ImportPortable6809()
    {
        uint[] words = Portable6809Words;
        A = (byte)words[(int)N.Word.A];
        B = (byte)words[(int)N.Word.B];
        DP = (byte)words[(int)N.Word.Dp];
        CC = (byte)words[(int)N.Word.Cc];
        X = (ushort)words[(int)N.Word.X];
        Y = (ushort)words[(int)N.Word.Y];
        U = (ushort)words[(int)N.Word.U];
        S = (ushort)words[(int)N.Word.S];
        PC = (ushort)words[(int)N.Word.Pc];
        _wordResult = (ushort)words[(int)N.Word.WordResult];
        _immediateStoreFlags = (byte)words[(int)N.Word.ImmediateStoreFlags];
        _pendingPage = (int)words[(int)N.Word.PendingPage];
        _indexedCycles = (int)words[(int)N.Word.IndexedCycles];
        _sync = words[(int)N.Word.Sync] != 0;
        _cwai = words[(int)N.Word.Cwai] != 0;
        _freeRun = words[(int)N.Word.FreeRun] != 0;
        _stackInitialized = words[(int)N.Word.StackInitialized] != 0;
        _portable6809Stage = (N.Stage)words[(int)N.Word.Continuation];
        _portable6809Opcode = (byte)words[(int)N.Word.Opcode];
        _portable6809Page = (int)words[(int)N.Word.Page];
        _portable6809Post = (byte)words[(int)N.Word.Post];
        _portable6809Prefixes = (int)words[(int)N.Word.Prefixes];
        _portable6809Basis = (ushort)words[(int)N.Word.Basis];
        _portable6809Start = unchecked((long)(words[(int)N.Word.StartProcessorLow]
            | ((ulong)words[(int)N.Word.StartProcessorHigh] << N.StateWordBits)));
    }

    private void AbandonPortable6809Continuation()
        => _portable6809Stage = N.Stage.Boundary;
}
