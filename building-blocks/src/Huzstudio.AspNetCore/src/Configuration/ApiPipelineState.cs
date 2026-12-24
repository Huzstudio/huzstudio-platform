namespace Huzstudio.AspNetCore;

internal static class ApiPipelineState
{
    internal const string ErrorBoundary = "Huzstudio.AspNetCore.ApiMiddleware";
    internal const string Ingress = "Huzstudio.AspNetCore.ApiIngress";
    internal const string Limits = "Huzstudio.AspNetCore.ApiLimits";
}
