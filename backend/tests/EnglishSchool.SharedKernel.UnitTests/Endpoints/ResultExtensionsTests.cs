using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EnglishSchool.SharedKernel.UnitTests.Endpoints;

public sealed class ResultExtensionsTests
{
    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.Unauthorized, StatusCodes.Status401Unauthorized)]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Locked, StatusCodes.Status423Locked)]
    [InlineData(ErrorType.Failure, StatusCodes.Status500InternalServerError)]
    public void Error_type_maps_to_status_code(ErrorType type, int expected)
    {
        type.ToStatusCode().ShouldBe(expected);
    }

    [Fact]
    public void Problem_includes_the_stable_code()
    {
        var problem = Error.NotFound("identity.learner_not_found", "No such learner.").ToProblem()
            .ShouldBeOfType<ProblemHttpResult>();

        problem.StatusCode.ShouldBe(404);
        problem.ProblemDetails.Extensions["code"].ShouldBe("identity.learner_not_found");
        problem.ProblemDetails.Detail.ShouldBe("No such learner.");
    }

    [Fact]
    public void Unexpected_failure_hides_the_internal_message()
    {
        var problem = Error.Failure("db.down", "Connection string host=secret failed").ToProblem()
            .ShouldBeOfType<ProblemHttpResult>();

        problem.StatusCode.ShouldBe(500);
        problem.ProblemDetails.Detail.ShouldBeNull();
    }

    [Fact]
    public void Validation_error_with_fields_becomes_validation_problem()
    {
        var fields = new Dictionary<string, string[]> { ["birthYear"] = ["identity.under_adult_age"] };

        var problem = Error.Validation("identity.under_adult_age", "Too young.", fields).ToProblem()
            .ShouldBeOfType<ValidationProblem>();

        problem.StatusCode.ShouldBe(400);
        problem.ProblemDetails.Errors["birthYear"].ShouldBe(["identity.under_adult_age"]);
        problem.ProblemDetails.Extensions["code"].ShouldBe("identity.under_adult_age");
    }

    [Fact]
    public void Non_validation_error_with_fields_keeps_its_own_status_and_the_fields()
    {
        var conflict = Error.Conflict("identity.username_taken", "Taken.") with
        {
            Fields = new Dictionary<string, string[]> { ["username"] = ["identity.username_taken"] },
        };

        var problem = conflict.ToProblem().ShouldBeOfType<ProblemHttpResult>();

        problem.StatusCode.ShouldBe(409);
        problem.ProblemDetails.Extensions["errors"].ShouldBeAssignableTo<IReadOnlyDictionary<string, string[]>>()!
            ["username"].ShouldBe(["identity.username_taken"]);
    }

    [Fact]
    public void Match_returns_the_success_result()
    {
        Result<int> result = 7;

        var http = result.Match(v => TypedResults.Ok(v));

        http.ShouldBeOfType<Ok<int>>().Value.ShouldBe(7);
    }

    [Fact]
    public void Match_returns_problem_for_failure()
    {
        var result = Result.Failure(Error.Forbidden("x.forbidden", "No."));

        var http = result.Match(TypedResults.NoContent);

        http.ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(403);
    }
}
