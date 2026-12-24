using Microsoft.AspNetCore.Http;
namespace Huzstudio.Platform.Hosting;

internal sealed class HealthProbeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, HealthProbeGate gate)
    {
        if (!await gate.Semaphore.WaitAsync(0, context.RequestAborted))
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return;
        }
        CancellationToken original = context.RequestAborted;
        using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(original);
        deadline.CancelAfter(TimeSpan.FromSeconds(2));
        context.RequestAborted = deadline.Token;
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (!original.IsCancellationRequested && deadline.IsCancellationRequested && !context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        }
        finally
        {
            context.RequestAborted = original;
            gate.Semaphore.Release();
        }
    }
}
