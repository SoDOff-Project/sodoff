using System.Collections.Concurrent;

namespace sodoff.Util;

// Remembers when each viking last sent a request, so clan lists can show who is online.
// Kept in memory only: everyone counts as offline after a server restart.
public static class OnlinePlayers {
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);
    private static readonly ConcurrentDictionary<int, DateTime> lastSeen = new();

    public static void Seen(int vikingId) => lastSeen[vikingId] = DateTime.UtcNow;

    public static bool IsOnline(int vikingId) =>
        lastSeen.TryGetValue(vikingId, out DateTime time) && DateTime.UtcNow - time < Window;
}
