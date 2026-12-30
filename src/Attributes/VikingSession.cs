using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sodoff.Model;
using sodoff.Util;

namespace sodoff.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public class VikingSession : Attribute, IAsyncActionFilter {
    public enum Modes { VIKING, USER, VIKING_OR_USER };

    public string ApiToken { get; set; } = "apiToken";
    public Modes Mode { get; set; } = Modes.VIKING;
    public bool  UseLock = false;

    private static Dictionary<string, RefSemaphore> semaphores = new();
    private sealed class RefSemaphore {
        public readonly SemaphoreSlim Sem = new(1, 1);
        public int Refs;
    }

    private static readonly Func<DBContext, Guid, Task<(Guid? UserId, int? VikingId)>> GetSessionKeys =
        EF.CompileAsyncQuery((DBContext c, Guid token) =>
            c.Sessions
             .Where(s => s.ApiToken == token)
             .Select(s => new ValueTuple<Guid?, int?>(s.UserId, s.VikingId))
             .FirstOrDefault());

    private static readonly Func<DBContext, Guid, Task<Session?>> GetSessionWithEntities =
        EF.CompileAsyncQuery((DBContext c, Guid token) =>
            c.Sessions
             .Include(s => s.User)
             .Include(s => s.Viking)
             .FirstOrDefault(s => s.ApiToken == token));

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next) {
        if (!context.HttpContext.Request.Form.ContainsKey(ApiToken)) {
            context.Result = new UnauthorizedObjectResult("Unauthorized") { StatusCode = 403 };
            return;
        }
        var token = Guid.Parse(context.HttpContext.Request.Form[ApiToken].ToString());
        DBContext ctx = context.HttpContext.RequestServices.GetService(typeof(DBContext)) as DBContext;

        if (!UseLock) {
            var s = await GetSessionWithEntities(ctx, token);
            if (s is null || PickId(s.UserId, s.VikingId) is null) {
                context.Result = new UnauthorizedObjectResult("Unauthorized") { StatusCode = 403 };
                return;
            }
            // every request with viking session counts as activity, used to show who is online in clan member list
            if (s.VikingId != null)
                OnlinePlayers.Seen(s.VikingId.Value);
            context.ActionArguments["user"] = s.User;
            context.ActionArguments["viking"] = s.Viking;
            await next();
            return;
        }

        var (userId, vikingId) = await GetSessionKeys(ctx, token);
        var id = PickId(userId, vikingId);
        if (id is null) {
            context.Result = new UnauthorizedObjectResult("Unauthorized") { StatusCode = 403 };
            return;
        }

        // same as above, for requests using lock
        if (vikingId != null)
            OnlinePlayers.Seen(vikingId.Value);

        // NOTE: we need to reload session.User / session.Viking after waiting on the semaphore,
        //       because the threads we are waiting on may have modified it
        RefSemaphore semaphoreRef = GetSemaphore(id);
        await semaphoreRef.Sem.WaitAsync();
        try {
            var s = await GetSessionWithEntities(ctx, token);
            if (s is null) {
                context.Result = new UnauthorizedObjectResult("Unauthorized") { StatusCode = 403 };
                return;
            }
            context.ActionArguments["user"] = s.User;
            context.ActionArguments["viking"] = s.Viking;
            await next();
        } finally {
            semaphoreRef.Sem.Release();
            FreeSemaphore(id, semaphoreRef);
        }
    }

    private static RefSemaphore GetSemaphore(string key) {
        lock (semaphores) {
            if (!semaphores.TryGetValue(key, out var e))
                semaphores[key] = e = new RefSemaphore();
            e.Refs++;
            return e;
        }
    }
    private static void FreeSemaphore(string key, RefSemaphore e) {
        lock (semaphores) {
            if (--e.Refs == 0)
                semaphores.Remove(key);
        }
    }

    private string? PickId(Guid? userId, int? vikingId) =>
    (Mode == Modes.VIKING || (Mode == Modes.VIKING_OR_USER && userId is null))
        ? vikingId?.ToString()
        : userId?.ToString();
}
