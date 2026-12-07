using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.SharedKernel.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EnglishSchool.Modules.Identity.Features.GetLearner;

internal static class GetLearnerEndpoint
{
    /// <summary><c>GET /api/v1/learners/{id}</c>: 200 for a learner on the caller's account, otherwise 404.</summary>
    public static RouteHandlerBuilder MapGetLearner(this IEndpointRouteBuilder learners) =>
        learners.MapGet("/{id:guid}", async (Guid id, GetLearnerHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, ct)).Match(l => TypedResults.Ok(l)))
            .WithName("GetLearner")
            .WithSummary("A learner on your account")
            .Produces<LearnerResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(p => p.RequireRole(Roles.AccountHolder));
}
