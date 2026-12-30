namespace sodoff.Util;

// Events waiting to be delivered to connected players by sodoff-mmo (it asks for them every 2 seconds).
// Nothing is lost when player is offline: the same information is in database and client reads it on login.
public static class MMOEvents {
    private record Event(int VikingId, string[] Data, DateTime Time);

    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);
    private static readonly List<Event> events = new();

    // makes client read the user message queue
    public static void SendQueueChanged(int vikingId) {
        lock (events) {
            RemoveExpired();
            events.Add(new Event(vikingId, new[] { "SPMN", "-1" }, DateTime.UtcNow));
        }
    }

    public static bool Any() {
        lock (events) {
            RemoveExpired();
            return events.Count > 0;
        }
    }

    public static ILookup<int, string[]> Take(HashSet<int> vikingIds) {
        lock (events) {
            List<Event> taken = events.Where(e => vikingIds.Contains(e.VikingId)).ToList();
            events.RemoveAll(e => vikingIds.Contains(e.VikingId));
            return taken.ToLookup(e => e.VikingId, e => e.Data);
        }
    }

    private static void RemoveExpired() => events.RemoveAll(e => DateTime.UtcNow - e.Time > Lifetime);
}
