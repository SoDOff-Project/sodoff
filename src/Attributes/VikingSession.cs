using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sodoff.Model;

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

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next) {
        DBContext ctx = context.HttpContext.RequestServices.GetService(typeof(DBContext)) as DBContext;

        // get session from apiToken

        if (!context.HttpContext.Request.Form.ContainsKey(ApiToken)) {
            context.Result = new UnauthorizedObjectResult("Unauthorized") { StatusCode = 403 };
            return;
        }

        Session? session = ctx.Sessions.FirstOrDefault(x => x.ApiToken == Guid.Parse(context.HttpContext.Request.Form[ApiToken].ToString()));

        // get viking / user id from session

        string? userVikingId = null;
        if (Mode == Modes.VIKING || (Mode == Modes.VIKING_OR_USER && session?.UserId is null) ) {
            userVikingId = session?.VikingId?.ToString();
        } else {
            userVikingId = session?.UserId?.ToString();
        }

        if (userVikingId is null) {
            context.Result = new UnauthorizedObjectResult("Unauthorized") { StatusCode = 403 };
            return;
        }

        // call next (with lock if requested)

        if (UseLock) {
            // NOTE: we can't refer to session.User / session.Viking here,
            //       because it may cause to ignore modifications from the threads we are waiting for
            //       we can use its only after vikingMutex.WaitOne()
            string semKey = "SoDOffViking:" + userVikingId;
            RefSemaphore semaphoreRef = GetSemaphore(semKey);
            try {
                await semaphoreRef.Sem.WaitAsync();
                context.ActionArguments["user"] = session.User;
                context.ActionArguments["viking"] = session.Viking;
                await next();
            } finally {
                semaphoreRef.Sem.Release();
                FreeSemaphore(semKey, semaphoreRef);
            }
        } else {
            context.ActionArguments["user"] = session.User;
            context.ActionArguments["viking"] = session.Viking;
            await next();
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
}
