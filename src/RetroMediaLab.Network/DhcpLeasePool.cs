using System.Net;
using System.Net.NetworkInformation;

namespace RetroMediaLab.Network;

internal sealed class DhcpLeasePool
{
    private readonly object _gate = new();
    private readonly TimeProvider _time;
    private readonly uint _first;
    private readonly uint _last;
    private readonly Dictionary<PhysicalAddress, IPAddress> _reservations = [];
    private readonly HashSet<uint> _reservedAddresses = [];
    private readonly Dictionary<PhysicalAddress, Lease> _leases = [];
    private readonly HashSet<uint> _leasedAddresses = [];

    private readonly record struct Lease(uint Address, DateTimeOffset Expires);

    internal DhcpLeasePool(Ipv4Configuration configuration, IReadOnlyDictionary<PhysicalAddress, IPAddress> reservations,
        TimeProvider? time = null)
    {
        _time = time ?? TimeProvider.System;
        _first = Ipv4Configuration.ReadAddress(configuration.DhcpFirst ?? throw new ArgumentException("Missing DHCP pool.", nameof(configuration)));
        _last = Ipv4Configuration.ReadAddress(configuration.DhcpLast!);
        foreach (var (mac, address) in reservations)
        {
            if (!configuration.IsHostAddress(address) || address.Equals(configuration.Gateway) ||
                !_reservedAddresses.Add(Ipv4Configuration.ReadAddress(address)))
                throw new ArgumentException("Each reservation must have a distinct host address other than the gateway.", nameof(reservations));
            _reservations.Add(mac, address);
        }
    }

    internal IPAddress? FindOrLease(PhysicalAddress mac, TimeSpan lifetime, IPAddress? requested = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lifetime, TimeSpan.Zero);
        lock (_gate)
        {
            if (_reservations.TryGetValue(mac, out var reservation))
                return requested is null || requested.Equals(reservation) ? reservation : null;

            DateTimeOffset now = _time.GetUtcNow();
            foreach (var (client, lease) in _leases)
                if (lease.Expires <= now)
                    ReleaseLease(client, lease);

            if (_leases.TryGetValue(mac, out Lease existing))
            {
                var current = Ipv4Configuration.WriteAddress(existing.Address);
                if (requested is not null && !requested.Equals(current))
                    return null;
                _leases[mac] = existing with { Expires = now + lifetime };
                return current;
            }

            if (requested is not null)
            {
                uint address = Ipv4Configuration.ReadAddress(requested);
                return address >= _first && address <= _last && IsAvailable(address) ? AddLease(address) : null;
            }

            for (uint address = _first; address <= _last; address++)
                if (IsAvailable(address))
                    return AddLease(address);
            return null;

            IPAddress AddLease(uint address)
            {
                _leases.Add(mac, new Lease(address, now + lifetime));
                _leasedAddresses.Add(address);
                return Ipv4Configuration.WriteAddress(address);
            }
        }
    }

    private bool IsAvailable(uint address) => !_reservedAddresses.Contains(address) && !_leasedAddresses.Contains(address);

    internal void Release(PhysicalAddress mac, IPAddress address)
    {
        uint value = Ipv4Configuration.ReadAddress(address);
        lock (_gate)
            if (_leases.TryGetValue(mac, out Lease lease) && lease.Address == value)
                ReleaseLease(mac, lease);
    }

    private void ReleaseLease(PhysicalAddress mac, Lease lease)
    {
        _leases.Remove(mac);
        _leasedAddresses.Remove(lease.Address);
    }
}
