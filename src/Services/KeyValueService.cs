using Microsoft.EntityFrameworkCore;
using sodoff.Model;

namespace sodoff.Services;
public class KeyValueService {

    private readonly DBContext ctx;

    public KeyValueService(DBContext ctx) {
        this.ctx = ctx;
    }

    public async Task<Model.PairData?> GetPairData(User? user, Viking? viking, string? userId, int pairId) {
        return (await CheckOwnerAndGetPairData(user, viking, userId, pairId)).Pair;
    }

    public async Task<bool> SetPairData(User? user, Viking? viking, string? userId, int pairId, Schema.PairData schemaData) {
        // Get the pair
        Dragon? dragon = null;
        var result = await CheckOwnerAndGetPairData(user, viking, userId, pairId);
        Model.PairData? pair = result.Pair;
        viking = result.Viking;
        user = result.User;
        dragon = result.Dragon;

        // Create the pair if it doesn't exist
        bool exists = true;
        if (pair is null) {
            pair = new Model.PairData {
                PairId = pairId,
                UserId = user?.Id,
                VikingId = viking?.Id,
                DragonId = dragon?.Id,
                Pairs = new List<Model.Pair>()
            };
            exists = false;
        }
        if (schemaData is null || schemaData.Pairs is null)
            return true;
        // Update or create the key-value pairs
        foreach (var p in schemaData.Pairs) {
            if (string.IsNullOrEmpty(p.PairValue))
                return false; // NOTE: The real server doesn't update anything if one value is empty
            var pairItem = pair.Pairs.FirstOrDefault(e => e.Key == p.PairKey);
            if (pairItem != null)
                pairItem.Value = p.PairValue;
            else {
                pairItem = new Model.Pair {
                    Key = p.PairKey,
                    Value = p.PairValue
                };
                pair.Pairs.Add(pairItem);
            }
        }

        if (!exists)
            ctx.PairData.Add(pair);
        await ctx.SaveChangesAsync();

        return true;
    }

    public Schema.PairData? ModelToSchema(Model.PairData? model) {
        if (model is null) return null;

        // Convert to schema class
        List<Schema.Pair> pairs = new List<Schema.Pair>();
        foreach (var p in model.Pairs) {
            pairs.Add(new Schema.Pair {
                PairKey = p.Key,
                PairValue = p.Value
            });
        }

        return new Schema.PairData { Pairs = pairs.ToArray() };
    }

    private async Task<(
        User? User,
        Viking? Viking,
        Dragon? Dragon,
        Model.PairData? Pair)> CheckOwnerAndGetPairData(User? user, Viking? viking, string? userId, int pairId) {
        Dragon? dragon = null;
        if (userId != null) {
            Guid userIdGuid = Guid.Parse(userId);

            // viking is most likely, then user, try to find a dragon if neither matches
            if (viking?.Uid == userIdGuid) {
                user = null;
            } else if ((user?.Id ?? viking?.UserId) == userIdGuid) {
                if (user is null)
                    user = await ctx.Users.AsNoTracking().FirstOrDefaultAsync(e => e.Id == viking!.UserId);
                viking = null;
            } else {
                user = null;
                if (viking != null)
                    dragon = await ctx.Dragons.AsNoTracking().FirstOrDefaultAsync(e => e.VikingId == viking.Id && e.EntityId == userIdGuid);
                viking = null;
            }
        }

        // NOTE: only one of (dragon, viking, user) can be not null here
        Model.PairData? pair = null;
        if (viking != null)
            pair = await ctx.PairData.Include(e => e.Pairs).FirstOrDefaultAsync(e => e.VikingId == viking.Id && e.PairId == pairId);
        else if (user != null)
            pair = await ctx.PairData.Include(e => e.Pairs).FirstOrDefaultAsync(e => e.UserId == user.Id && e.PairId == pairId);
        else if (dragon != null)
            pair = await ctx.PairData.Include(e => e.Pairs).FirstOrDefaultAsync(e => e.DragonId == dragon.Id && e.PairId == pairId);

        return (user, viking, dragon, pair);
    }
}
