using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V42Bis;
public abstract partial class V42BisBase : ModemBufferedTransformer
{
    protected sealed class Node(byte character = 0, Node? parent = null)
    {
        private static readonly Node RootParent = new();
        public byte Character = character;
        public Node? Parent = parent;
        private readonly SortedDictionary<int, Node> _children = new();
        public bool IsLeaf() => _children.Count == 0;
        public bool IsFree() => Parent is null;
        public bool IsRoot() => ReferenceEquals(Parent, RootParent);
        public Node? GetChild(byte octet)
        {
            if (!_children.TryGetValue(octet, out Node? child))
                return null;
            return child;
        }

        public void AddChild(Node child) => _children[child.Character] = child;
        public void RemoveChild(Node child)
        {
            _children.Remove(child.Character);
            child.Parent = null;
        }

        public static Node ContextRoot => RootParent;

        public void SetValues(byte character, Node? parent)
        {
            Character = character;
            Parent = parent;
            _children.Clear();
        }
    }

    protected sealed partial class Dictionary
    {
        private readonly Node[] _nodes;
        private readonly Dictionary<Node, int> _indices = new();
        public Dictionary(uint maxCodeWords)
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

        public Node Get(ushort code) => _nodes[code];
        public ushort GetCode(Node node) => unchecked((ushort)_indices[node]);
        public Node? GetChild(ushort code, byte childCharacter) => _nodes[code].GetChild(childCharacter);
        public void Reset()
        {
            for (uint i = ReservedCodeWords; i < FirstCodeWord; i++)
                _nodes[i].SetValues((byte)(i - ReservedCodeWords), Node.ContextRoot);
            for (uint i = FirstCodeWord; i < (uint)_nodes.Length; i++)
                _nodes[i].SetValues(0, null);
        }

        public void AddChild(ushort childCode, Node parent, byte childCharacter)
        {
            Node child = _nodes[childCode];
            child.SetValues(childCharacter, parent);
            parent.AddChild(child);
        }

        public void CaptureContext(BinaryWriter writer)
        {
            writer.Write(_nodes.Length);
            foreach (var node in _nodes)
            {
                writer.Write(node.Character);
                writer.Write(node.IsRoot() ? -2 : node.IsFree() ? -1 : _indices[node.Parent!]);
            }
        }

        public void RestoreContext(BinaryReader reader)
        {
            int count = reader.ReadInt32();
            if (count != _nodes.Length)
                throw new InvalidDataException(ModemContextFunctions.InvalidContext);
            int[] parents = new int[count];
            for (int i = 0; i < count; i++)
            {
                byte character = reader.ReadByte();
                parents[i] = reader.ReadInt32();
                if (parents[i] < -2 || parents[i] >= count || parents[i] == i)
                    throw new InvalidDataException(ModemContextFunctions.InvalidContext);
                _nodes[i].SetValues(character, null);
            }

            for (int i = 0; i < count; i++)
            {
                var node = _nodes[i];
                node.Parent = parents[i] == -2 ? Node.ContextRoot : parents[i] == -1 ? null : _nodes[parents[i]];
                if (parents[i] >= 0)
                    node.Parent!.AddChild(node);
            }
        }
    }
}
