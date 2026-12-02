using EnglishSchool.SharedKernel.Results;

namespace EnglishSchool.SharedKernel.UnitTests.Results;

public sealed class ResultTests
{
    private static readonly Error SomeError = Error.Conflict("test.conflict", "Conflict.");

    [Fact]
    public void Success_has_no_error()
    {
        var result = Result.Success();

        result.IsSuccess.ShouldBeTrue();
        result.IsFailure.ShouldBeFalse();
        result.Error.ShouldBeNull();
    }

    [Fact]
    public void Failure_carries_the_error()
    {
        var result = Result.Failure(SomeError);

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SomeError);
    }

    [Fact]
    public void Failure_rejects_a_null_error()
    {
        Should.Throw<ArgumentNullException>(() => Result.Failure(null!));
    }

    [Fact]
    public void Generic_success_exposes_the_value()
    {
        Result<int> result = 42;

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
    }

    [Fact]
    public void Generic_failure_throws_when_the_value_is_read()
    {
        Result<int> result = SomeError;

        result.IsFailure.ShouldBeTrue();
        var ex = Should.Throw<InvalidOperationException>(() => _ = result.Value);
        ex.Message.ShouldContain("test.conflict");
    }

    [Fact]
    public void Validation_error_keeps_field_messages()
    {
        var fields = new Dictionary<string, string[]> { ["email"] = ["identity.email_invalid"] };

        var error = Error.Validation("validation.failed", "Invalid.", fields);

        error.Type.ShouldBe(ErrorType.Validation);
        error.Fields.ShouldNotBeNull();
        error.Fields["email"].ShouldBe(["identity.email_invalid"]);
    }
}
