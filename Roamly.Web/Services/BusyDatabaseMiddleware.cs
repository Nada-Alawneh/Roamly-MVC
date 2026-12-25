using Microsoft.Data.SqlClient;

namespace Roamly.Web.Services;

// Two people can save at the same moment, and SQL Server then undoes one of the two (error 1205).
// Nothing of that request was saved, so it runs again instead of showing an error page.
public sealed class BusyDatabaseMiddleware(RequestDelegate next, IServiceScopeFactory scopes)
{
    private const int Tries = 4;

    public async Task InvokeAsync(HttpContext context)
    {
        if (!HttpMethods.IsPost(context.Request.Method) || !context.Request.HasFormContentType)
        {
            await next(context);
            return;
        }

        // Read once here, so every try sees the same form.
        await context.Request.ReadFormAsync(context.RequestAborted);
        var services = context.RequestServices;
        var items = context.Items.ToArray();
        for (var attempt = 1; ; attempt++)
        {
            await using var scope = attempt == 1 ? (AsyncServiceScope?)null : scopes.CreateAsyncScope();
            context.RequestServices = scope?.ServiceProvider ?? services;
            try
            {
                await next(context);
                return;
            }
            catch (Exception error) when (attempt < Tries && !context.Response.HasStarted && WasUndone(error))
            {
                context.Items.Clear();
                foreach (var (key, value) in items) context.Items[key] = value;
                await Task.Delay(Random.Shared.Next(40, 160) * attempt, context.RequestAborted);
            }
            finally { context.RequestServices = services; }
        }
    }

    private static bool WasUndone(Exception? error)
    {
        for (; error is not null; error = error.InnerException)
            if (error is SqlException { Number: 1205 }) return true;
        return false;
    }
}
