namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminApprovalEndpoints
{
    internal static void MapAdminApprovals(this WebApplication app)
    {
        var group = app.MapGroup("/admin/v1/approvals").RequireAuthorization().AddEndpointFilter<AdminCsrfFilter>();
        group.MapGet("/", (string? status, HttpContext context, AdminApprovalService approvals) => approvals.ListAsync(context, status));
        group.MapPost("/", (AdminApprovalCreateRequest request, HttpContext context, AdminApprovalService approvals) => approvals.CreateAsync(request, context))
            .Produces(201).ProducesProblem(400).ProducesProblem(403).ProducesProblem(409);
        foreach (string decision in new[] { "approve", "reject", "cancel" })
        {
            string selected = decision;
            group.MapPost("/{id:guid}/" + selected, (Guid id, AdminApprovalDecisionRequest? request, HttpContext context, AdminApprovalService approvals) => approvals.DecideAsync(id, selected, request, context))
                .Produces(200).ProducesProblem(403).ProducesProblem(409).ProducesProblem(412).ProducesProblem(428);
        }
    }
}
