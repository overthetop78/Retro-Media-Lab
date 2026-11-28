namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed class PicoTreeNode
{
    internal object? Key;
    internal PicoTreeNode Parent = null!;
    internal PicoTreeNode Left = null!;
    internal PicoTreeNode Right = null!;
    internal byte Color;
}

internal delegate void PicoTreeDrop(PicoTree tree);
internal delegate int PicoTreeDestroy(PicoTree tree, PicoTreeDeleteKey delete);
internal delegate int PicoTreeDeleteKey(ref object? key);

internal sealed partial class PicoTree
{
    internal const byte UsePicoPage0Zalloc = 1;
    internal const byte UsePicoZalloc = 2;
    internal PicoTreeNode Root { get; private set; } = Leaf;
    private readonly Comparison<object> _compare;
    private readonly Action<int> _setError;
    private readonly Func<PicoTreeNode?>? _allocatePageZero;
    private readonly Action<PicoTreeNode>? _freePageZero;

    internal PicoTree(Comparison<object> compare, Action<int> setError,
        Func<PicoTreeNode?>? allocatePageZero = null, Action<PicoTreeNode>? freePageZero = null)
    {
        _compare = compare;
        _setError = setError;
        _allocatePageZero = allocatePageZero;
        _freePageZero = freePageZero;
    }

    internal partial object? Insert(object key);
    internal partial object? InsertImplementation(object key, byte allocator);
    internal partial object? Delete(object? key);
    internal partial object? DeleteImplementation(object? key, byte allocator);
    internal partial object? FindKey(object key);
    internal partial bool Empty();
    internal partial PicoTreeNode? FindNode(object key);
    internal partial object? First();
    internal partial object? Last();
    internal static partial PicoTreeNode LastNode(PicoTreeNode node);
    internal static partial PicoTreeNode FirstNode(PicoTreeNode node);
    internal static partial PicoTreeNode? Next(PicoTreeNode? node);
    internal static partial PicoTreeNode Previous(PicoTreeNode node);

    internal IEnumerable<PicoTreeNode> Traverse()
    {
        for (PicoTreeNode node = FirstNode(Root); node != Leaf; node = Next(node)!)
            yield return node;
    }

    internal IEnumerable<PicoTreeNode> TraverseReverse()
    {
        for (PicoTreeNode node = LastNode(Root); node != Leaf; node = Previous(node))
            yield return node;
    }

    internal IEnumerable<PicoTreeNode> TraverseSafe()
    {
        for (PicoTreeNode node = FirstNode(Root); node != Leaf;)
        {
            PicoTreeNode next = Next(node)!;
            yield return node;
            node = next;
        }
    }

    internal IEnumerable<PicoTreeNode> TraverseReverseSafe()
    {
        for (PicoTreeNode node = LastNode(Root); node != Leaf;)
        {
            PicoTreeNode previous = Previous(node);
            yield return node;
            node = previous;
        }
    }
}
