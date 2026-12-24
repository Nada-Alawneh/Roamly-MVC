using System.Diagnostics;

namespace Roamly.Web.Services;

// A visitor who leaves or refreshes before a page finishes cancels its database work. That is normal, not an error.
public sealed class ClosedRequestMiddleware(RequestDelegate next)
{
    [DebuggerDisableUserUnhandledExceptions]
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        // SQL Server reports a query cancelled halfway as error 0 instead of a cancellation.
        catch (Exception error) when (context.RequestAborted.IsCancellationRequested &&
            (error is OperationCanceledException or Microsoft.Data.SqlClient.SqlException { Number: 0 }))
        {
            if (!context.Response.HasStarted) context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
        }
    }
}
