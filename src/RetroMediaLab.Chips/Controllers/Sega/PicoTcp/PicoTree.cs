namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed partial class PicoTree
{
    private const byte Red = 0;
    private const byte Black = 1;
    private const int ErrorOutOfMemory = 12;
    private const int ErrorExists = 17;
    internal static readonly PicoTreeNode Leaf = CreateLeaf();

    private static PicoTreeNode CreateLeaf()
    {
        var leaf = new PicoTreeNode { Color = Black };
        leaf.Parent = leaf.Left = leaf.Right = leaf;
        return leaf;
    }

    internal static partial PicoTreeNode FirstNode(PicoTreeNode node)
    {
        while (node.Left != Leaf)
            node = node.Left;
        return node;
    }

    internal static partial PicoTreeNode LastNode(PicoTreeNode node)
    {
        while (node.Right != Leaf)
            node = node.Right;
        return node;
    }

    internal static partial PicoTreeNode? Next(PicoTreeNode? node)
    {
        if (node is null)
            return null;
        if (node.Right != Leaf)
        {
            node = node.Right;
            while (node.Left != Leaf)
                node = node.Left;
        }
        else if (node.Parent != Leaf && node == node.Parent.Left)
        {
            node = node.Parent;
        }
        else
        {
            while (node.Parent != Leaf && node == node.Parent.Right)
                node = node.Parent;
            node = node.Parent;
        }
        return node;
    }

    internal static partial PicoTreeNode Previous(PicoTreeNode node)
    {
        if (node.Left != Leaf)
        {
            node = node.Left;
            while (node.Right != Leaf)
                node = node.Right;
        }
        else if (node.Parent != Leaf && node == node.Parent.Right)
        {
            node = node.Parent;
        }
        else
        {
            while (node != Leaf && node == node.Parent.Left)
                node = node.Parent;
            node = node.Parent;
        }
        return node;
    }

    internal partial object? Insert(object key) => InsertImplementation(key, UsePicoZalloc);

    private void InsertNode(PicoTreeNode insert)
    {
        PicoTreeNode node = Root;
        PicoTreeNode last = Leaf;
        while (node != Leaf)
        {
            last = node;
            int result = _compare(insert.Key!, node.Key!);
            node = result < 0 ? node.Left : node.Right;
        }
        insert.Parent = last;
        if (last == Leaf)
            Root = insert;
        else if (_compare(insert.Key!, last.Key!) < 0)
            last.Left = insert;
        else
            last.Right = insert;
    }

    internal partial object? InsertImplementation(object key, byte allocator)
    {
        object? localKey = Root != Leaf ? FindKey(key) : null;
        if (localKey is not null)
        {
            _setError(ErrorExists);
            return localKey;
        }
        PicoTreeNode? insert = CreateNode(key, allocator);
        if (insert is null)
        {
            _setError(ErrorOutOfMemory);
            return Leaf;
        }
        InsertNode(insert);
        FixInsertCollisions(insert);
        return null;
    }

    internal partial PicoTreeNode? FindNode(object key)
    {
        PicoTreeNode found = Root;
        while (found != Leaf)
        {
            int result = _compare(found.Key!, key);
            if (result == 0)
                return found;
            if (result < 0)
                found = found.Right;
            else
                found = found.Left;
        }
        return null;
    }

    internal partial object? FindKey(object key) => FindNode(key)?.Key;

    internal partial object? First() => FirstNode(Root).Key;

    internal partial object? Last() => LastNode(Root).Key;

    private byte DeleteNode(PicoTreeNode node, out PicoTreeNode replacement)
    {
        PicoTreeNode min = FirstNode(node.Right);
        byte nodeColor = min.Color;
        replacement = min.Right;
        if (min.Parent == node && replacement != Leaf)
        {
            replacement.Parent = min;
        }
        else
        {
            SwitchNodes(min, min.Right);
            min.Right = node.Right;
            if (min.Right != Leaf)
                min.Right.Parent = min;
        }
        SwitchNodes(node, min);
        min.Left = node.Left;
        if (min.Left != Leaf)
            min.Left.Parent = min;
        min.Color = node.Color;
        return nodeColor;
    }

    private byte DeleteCheckSwitch(PicoTreeNode node, out PicoTreeNode replacement)
    {
        byte nodeColor = node.Color;
        if (node.Left == Leaf)
        {
            replacement = node.Right;
            SwitchNodes(node, node.Right);
        }
        else if (node.Right == Leaf)
        {
            replacement = node.Left;
            SwitchNodes(node, node.Left);
        }
        else
        {
            nodeColor = DeleteNode(node, out replacement);
        }
        return nodeColor;
    }

    internal partial object? Delete(object? key) => DeleteImplementation(key, UsePicoZalloc);

    internal partial object? DeleteImplementation(object? key, byte allocator)
    {
        if (key is null)
            return null;
        PicoTreeNode? node = FindNode(key);
        if (node is null)
            return null;
        object? removed = node.Key;
        byte nodeColor = DeleteCheckSwitch(node, out PicoTreeNode replacement);
        if (nodeColor == Black)
            FixDeleteCollisions(replacement);
        if (allocator != UsePicoZalloc)
            _freePageZero?.Invoke(node);
        return removed;
    }

    internal partial bool Empty() => Root == Leaf;

    private void RotateLeft(PicoTreeNode node)
    {
        PicoTreeNode temp = node.Right;
        if (temp == Leaf)
            return;
        node.Right = temp.Left;
        if (temp.Left != Leaf)
            temp.Left.Parent = node;
        temp.Parent = node.Parent;
        if (node.Parent == Leaf)
            Root = temp;
        else if (node == node.Parent.Left)
            node.Parent.Left = temp;
        else
            node.Parent.Right = temp;
        temp.Left = node;
        node.Parent = temp;
    }

    private void RotateRight(PicoTreeNode node)
    {
        PicoTreeNode temp = node.Left;
        node.Left = temp.Right;
        if (temp == Leaf)
            return;
        if (temp.Right != Leaf)
            temp.Right.Parent = node;
        temp.Parent = node.Parent;
        if (node.Parent == Leaf)
            Root = temp;
        else if (node == node.Parent.Right)
            node.Parent.Right = temp;
        else
            node.Parent.Left = temp;
        temp.Right = node;
        node.Parent = temp;
    }

    private PicoTreeNode? CreateNode(object key, byte allocator)
    {
        PicoTreeNode? temp;
        try
        {
            temp = allocator == UsePicoZalloc ? new PicoTreeNode() : _allocatePageZero?.Invoke();
        }
        catch (OutOfMemoryException)
        {
            return null;
        }
        if (temp is null)
            return null;
        temp.Key = key;
        temp.Parent = temp.Left = temp.Right = Leaf;
        temp.Color = Red;
        return temp;
    }

    private void FixInsertCollisions(PicoTreeNode node)
    {
        while (node.Parent.Color == Red && node.Parent.Parent != Leaf)
        {
            if (node.Parent == node.Parent.Parent.Right)
            {
                PicoTreeNode temp = node.Parent.Parent.Left;
                if (temp.Color == Red)
                {
                    node.Parent.Color = Black;
                    temp.Color = Black;
                    node.Parent.Parent.Color = Red;
                    node = node.Parent.Parent;
                }
                else if (temp.Color == Black)
                {
                    if (node == node.Parent.Left)
                    {
                        node = node.Parent;
                        RotateRight(node);
                    }
                    node.Parent.Color = Black;
                    node.Parent.Parent.Color = Red;
                    RotateLeft(node.Parent.Parent);
                }
            }
            else if (node.Parent == node.Parent.Parent.Left)
            {
                PicoTreeNode temp = node.Parent.Parent.Right;
                if (temp.Color == Red)
                {
                    node.Parent.Color = Black;
                    temp.Color = Black;
                    node.Parent.Parent.Color = Red;
                    node = node.Parent.Parent;
                }
                else if (temp.Color == Black)
                {
                    if (node == node.Parent.Right)
                    {
                        node = node.Parent;
                        RotateLeft(node);
                    }
                    node.Parent.Color = Black;
                    node.Parent.Parent.Color = Red;
                    RotateRight(node.Parent.Parent);
                }
            }
        }
        Root.Color = Black;
    }

    private void SwitchNodes(PicoTreeNode from, PicoTreeNode to)
    {
        if (from.Parent == Leaf)
            Root = to;
        else if (from != Leaf)
        {
            if (from == from.Parent.Left)
                from.Parent.Left = to;
            else
                from.Parent.Right = to;
        }
        if (to != Leaf)
            to.Parent = from.Parent;
    }

    private void FixDeleteCollisions(PicoTreeNode node)
    {
        while (node != Root && node.Color == Black && node != Leaf)
        {
            if (node == node.Parent.Left)
            {
                PicoTreeNode temp = node.Parent.Right;
                if (temp.Color == Red)
                {
                    temp.Color = Black;
                    node.Parent.Color = Red;
                    RotateLeft(node.Parent);
                    temp = node.Parent.Right;
                }
                if (temp.Left.Color == Black && temp.Right.Color == Black)
                {
                    temp.Color = Red;
                    node = node.Parent;
                }
                else
                {
                    if (temp.Right.Color == Black)
                    {
                        temp.Left.Color = Black;
                        temp.Color = Red;
                        RotateRight(temp);
                        temp = temp.Parent.Right;
                    }
                    temp.Color = node.Parent.Color;
                    node.Parent.Color = Black;
                    temp.Right.Color = Black;
                    RotateLeft(node.Parent);
                    node = Root;
                }
            }
            else
            {
                PicoTreeNode temp = node.Parent.Left;
                if (temp.Color == Red)
                {
                    temp.Color = Black;
                    node.Parent.Color = Red;
                    RotateRight(node.Parent);
                    temp = node.Parent.Left;
                }
                if (temp.Right.Color == Black && temp.Left.Color == Black)
                {
                    temp.Color = Red;
                    node = node.Parent;
                }
                else
                {
                    if (temp.Left.Color == Black)
                    {
                        temp.Right.Color = Black;
                        temp.Color = Red;
                        RotateLeft(temp);
                        temp = temp.Parent.Left;
                    }
                    temp.Color = node.Parent.Color;
                    node.Parent.Color = Black;
                    temp.Left.Color = Black;
                    RotateRight(node.Parent);
                    node = Root;
                }
            }
        }
        node.Color = Black;
    }
}
