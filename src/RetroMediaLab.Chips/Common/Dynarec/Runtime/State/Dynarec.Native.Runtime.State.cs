using System;
using System.Collections.Generic;
using RetroMediaLab.Chips.Common.Multithreading;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class NativeRuntime
    {
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ExecutionStorage _execution;
        private readonly GuestMemory _memory;
        private readonly ServiceSet _services;
        private readonly IRegionFrontend _frontend;
        private readonly TranslationIdentity _identity;
        private readonly int _stateBytes;
        private readonly INativeBackend _backend;
        private readonly HostLayout _layout;
        private readonly DispatchGeometry _dispatch;
        private BindingDomain? _lastDomain;
        private readonly Dictionary<TranslationDomainKey, BindingDomain> _domains = [];
        private readonly LinkedList<(BindingDomain Owner, ulong Pc)> _retirementOrder = new();
        private readonly int _maximumBindings;
        private readonly NativeImage _entryFrame;
        private readonly SharedCodeCache _codeCache = new();
        private CodeArena.ArenaOwner? _arena;
        private SharedCodeCache.CodeLease? _entry;
        private SharedCodeCache.CodeLease? _missing;
        private ServiceSet.ServiceLease? _serviceLease;
        private GuestMemory.ExecutionLease? _memoryLease;
        private IDisposable? _memorySubscription;
        private bool _emptyDomainsPending;
        private ExecutionGroup.Registration? _groupRegistration;
        private bool _running;
        private bool _disposed;

        private ExecutionReferences _boundReferences;
        private bool _hasBoundReferences;
    }
}
