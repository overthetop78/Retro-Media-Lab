using System.Diagnostics;
using System.Text;

namespace RetroMediaLab.Chips.Controllers.Sega.PicoTcp;

internal sealed unsafe partial class PicoProtocolScheduler
{
    private sealed class RoundRobin(PicoTree tree)
    {
        internal readonly PicoTree Tree = tree;
        internal PicoTreeNode? Input;
        internal PicoTreeNode? Output;
    }

    private readonly RoundRobin _datalink;
    private readonly RoundRobin _network;
    private readonly RoundRobin _transport;
    private readonly RoundRobin _socket;
    private readonly PicoTreeDestroy _destroy;

    internal PicoProtocolScheduler(Action<int> setError, PicoTreeDestroy destroy)
    {
        _datalink = new RoundRobin(new PicoTree(Compare, setError));
        _network = new RoundRobin(new PicoTree(Compare, setError));
        _transport = new RoundRobin(new PicoTree(Compare, setError));
        _socket = new RoundRobin(new PicoTree(Compare, setError));
        _destroy = destroy;
    }

    private static int Compare(object first, object second)
    {
        var a = (PicoProtocol)first;
        var b = (PicoProtocol)second;
        if (a.Hash < b.Hash)
            return -1;
        if (a.Hash > b.Hash)
            return 1;
        return 0;
    }

    private static int LoopInput(PicoProtocol protocol, int score)
    {
        while (score > 0)
        {
            if (protocol.Input.Frames == 0)
                break;

            PicoFrame* frame = protocol.Input.Dequeue();
            if (frame != null && protocol.ProcessInput(protocol, frame) > 0)
                score--;
        }
        return score;
    }

    private static int LoopOutput(PicoProtocol protocol, int score)
    {
        while (score > 0)
        {
            if (protocol.Output.Frames == 0)
                break;

            PicoFrame* frame = protocol.Output.Dequeue();
            if (frame != null && protocol.ProcessOutput(protocol, frame) > 0)
                score--;
        }
        return score;
    }

    private static int Loop(PicoProtocol protocol, int score, int direction)
    {
        if (direction == DirectionIn)
            score = LoopInput(protocol, score);
        else if (direction == DirectionOut)
            score = LoopOutput(protocol, score);
        return score;
    }

    private static PicoTreeNode InitializeRoundRobin(RoundRobin roundRobin, int direction)
    {
        roundRobin.Input ??= PicoTree.FirstNode(roundRobin.Tree.Root);
        roundRobin.Output ??= PicoTree.FirstNode(roundRobin.Tree.Root);
        return direction == DirectionIn ? roundRobin.Input : roundRobin.Output;
    }

    private static void EndRoundRobin(RoundRobin roundRobin, int direction, PicoTreeNode last)
    {
        if (direction == DirectionIn)
            roundRobin.Input = last;
        else
            roundRobin.Output = last;
    }

    private static int GenericLoop(RoundRobin roundRobin, int score, int direction)
    {
        PicoTreeNode nextNode = InitializeRoundRobin(roundRobin, direction);
        var next = (PicoProtocol?)nextNode.Key;
        PicoProtocol? start = next;

        while (score > 1 && next is not null)
        {
            score = Loop(next, score, direction);
            nextNode = PicoTree.Next(nextNode)!;
            next = (PicoProtocol?)nextNode.Key;
            if (next is null)
            {
                nextNode = PicoTree.FirstNode(roundRobin.Tree.Root);
                next = (PicoProtocol?)nextNode.Key;
            }

            if (next == start)
                break;
        }

        EndRoundRobin(roundRobin, direction, nextNode);
        return score;
    }

    internal partial int DatalinkLoop(int score, int direction) => GenericLoop(_datalink, score, direction);
    internal partial int NetworkLoop(int score, int direction) => GenericLoop(_network, score, direction);
    internal partial int TransportLoop(int score, int direction) => GenericLoop(_transport, score, direction);
    internal partial int SocketLoop(int score, int direction) => GenericLoop(_socket, score, direction);
    internal static partial int ProtocolsLoop(int score) => score;

    private static void ResetRoundRobin(RoundRobin roundRobin)
    {
        roundRobin.Input = null;
        roundRobin.Output = null;
    }

    internal partial void Initialize(PicoProtocol? protocol)
    {
        if (protocol is null)
            return;

        ReadOnlySpan<byte> name = protocol.Name;
        int end = name.IndexOf((byte)0);
        if (end >= 0)
            name = name[..end];
        protocol.Hash = PicoConstants.Hash(name);

        RoundRobin roundRobin;
        switch (protocol.Layer)
        {
            case PicoProtocolLayer.Datalink:
                roundRobin = _datalink;
                break;
            case PicoProtocolLayer.Network:
                roundRobin = _network;
                break;
            case PicoProtocolLayer.Transport:
                roundRobin = _transport;
                break;
            case PicoProtocolLayer.Socket:
                roundRobin = _socket;
                break;
            default:
                Debug.WriteLine($"Unknown protocol: {Encoding.ASCII.GetString(name)} (layer: {(int)protocol.Layer})");
                return;
        }

        if (roundRobin.Tree.Insert(protocol) is not null)
        {
            Debug.WriteLine($"Failed to insert protocol {Encoding.ASCII.GetString(name)}");
            return;
        }

        ResetRoundRobin(roundRobin);
        Debug.WriteLine($"Protocol {Encoding.ASCII.GetString(name)} registered (layer: {(int)protocol.Layer}).");
    }

    private static int DeinitializeProtocol(ref object? key)
    {
        var protocol = (PicoProtocol)key!;
        protocol.Input.Empty();
        protocol.Input.Deinitialize();
        protocol.Output.Empty();
        protocol.Output.Deinitialize();
        return 0;
    }

    internal partial void Deinitialize()
    {
        _destroy(_datalink.Tree, DeinitializeProtocol);
        ResetRoundRobin(_datalink);
        _destroy(_network.Tree, DeinitializeProtocol);
        ResetRoundRobin(_network);
        _destroy(_transport.Tree, DeinitializeProtocol);
        ResetRoundRobin(_transport);
        _destroy(_socket.Tree, DeinitializeProtocol);
        ResetRoundRobin(_socket);
    }
}
