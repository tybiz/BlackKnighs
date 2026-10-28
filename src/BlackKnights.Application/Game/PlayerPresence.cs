namespace BlackKnights.Application.Game;

/// <summary>Counts live hub connections per user (one user may have several).</summary>
public sealed class PlayerPresence
{
    readonly object _gate = new();
    readonly Dictionary<Guid, int> _connections = [];

    /// <returns>True if this is the user's first connection (the user just came online).</returns>
    public bool Connected(Guid userId)
    {
        lock (_gate)
        {
            _connections[userId] = _connections.GetValueOrDefault(userId) + 1;
            return _connections[userId] == 1;
        }
    }

    /// <returns>True if this was the user's last connection (the user just went offline).</returns>
    public bool Disconnected(Guid userId)
    {
        lock (_gate)
        {
            var count = _connections.GetValueOrDefault(userId) - 1;
            if (count > 0)
            {
                _connections[userId] = count;
                return false;
            }
            return _connections.Remove(userId);
        }
    }

    public bool IsOnline(Guid userId)
    {
        lock (_gate) return _connections.ContainsKey(userId);
    }
}
