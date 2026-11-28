namespace RetroMediaLab.Chips.Controllers.Sega.Modem;

internal sealed class ModemV42BisException(string message) : Exception(message);

internal abstract partial class ModemV42BisBase : ModemBufferedTransformer
{
    protected const uint CharacterSize = 8;
    protected const uint AlphabetSize = 1u << (int)CharacterSize;
    protected const uint ReservedCodeWords = 3;
    protected const uint FirstCodeWord = AlphabetSize + ReservedCodeWords;
    protected const uint MinTotalCodeWords = 512;
    protected const int DefaultStringSize = 6;
    protected const int MaxStringSize = 250;

    protected sealed class Node(byte character = 0, Node? parent = null)
    {
        private static readonly Node RootParent = new();

        internal byte Character = character;
        internal Node? Parent = parent;
        private readonly SortedDictionary<int, Node> _children = new();

        internal bool IsLeaf() => _children.Count == 0;

        internal bool IsFree() => Parent is null;

        internal bool IsRoot() => ReferenceEquals(Parent, RootParent);

        internal Node? GetChild(byte octet)
        {
            if (!_children.TryGetValue(octet, out Node? child))
                return null;
            return child;
        }

        internal void AddChild(Node child) => _children[child.Character] = child;

        internal void RemoveChild(Node child)
        {
            _children.Remove(child.Character);
            child.Parent = null;
        }

        internal static Node MakeRootNode(byte character) => new(character, RootParent);

        internal void Assign(Node value)
        {
            Character = value.Character;
            Parent = value.Parent;
            _children.Clear();
        }
    }

    protected sealed partial class Dictionary
    {
        private readonly Node[] _nodes;
        private readonly Dictionary<Node, int> _indices = new();

        internal Dictionary(uint maxCodeWords)
        {
            _nodes = new Node[maxCodeWords];
            for (int i = 0; i < _nodes.Length; i++)
            {
                Node node = new();
                _nodes[i] = node;
                _indices.Add(node, i);
            }
            Reset();
        }

        internal Node Get(ushort code) => _nodes[code];

        internal ushort GetCode(Node node) => unchecked((ushort)_indices[node]);

        internal Node? GetChild(ushort code, byte childCharacter) => _nodes[code].GetChild(childCharacter);
    }

    protected ModemV42BisBase(uint maxCodeWords, int maxStringLength)
    {
        _maxCodeWords = maxCodeWords;
        _maxStringLength = maxStringLength;
        _dict = new(maxCodeWords);
    }

    protected void Push(byte value) => Buffer.Enqueue(value);

    protected virtual void CheckDictSize()
    {
    }

    protected readonly uint _maxCodeWords;
    protected readonly int _maxStringLength;
    protected uint _nextCodeWord = FirstCodeWord;
    protected uint _codeWordSize = CharacterSize + 1;
    protected uint _codeWordThreshold = 2 * AlphabetSize;
    protected readonly Dictionary _dict;
    protected int _lastAddedCode = -1;
    protected int _matchLen;
    protected int _curCode = -1;
    protected bool _transparent = true;
    protected bool _modeTransition;
    protected byte _escapeCode;
}

internal sealed partial class ModemV42BisCompressor : ModemV42BisBase
{
    internal void Flush() => Flush(false);

    private int _compressTest;
    private int _compressTestCount = 64;
    private uint _outBitBuf;
    private int _outBitPos;
}

internal sealed partial class ModemV42BisDecompressor : ModemV42BisBase
{
    private bool _escaped;
    private uint _inputBitBuffer;
    private int _inputBitCount;
    private readonly List<byte> _decodeBuffer = [];
}
