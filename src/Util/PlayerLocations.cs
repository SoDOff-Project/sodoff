using System.Collections.Concurrent;

namespace sodoff.Util;

// Remembers where in the MMO each viking is, as reported by sodoff-mmo. Used to visit other players.
public static class PlayerLocations {
    public record Location(int ClientId, string Zone, int RoomId);

    private static readonly ConcurrentDictionary<int, Location> locations = new();

    // each player has only one location, entering a new room replaces the previous one
    public static void Set(int vikingId, Location location) => locations[vikingId] = location;

    public static Location? Get(int vikingId) => locations.GetValueOrDefault(vikingId);

    // clientId is checked to not lose the new location when an old connection closes after a reconnect
    public static void Remove(int vikingId, int clientId) {
        if (locations.TryGetValue(vikingId, out Location? location) && location.ClientId == clientId)
            locations.TryRemove(KeyValuePair.Create(vikingId, location));
    }
}
