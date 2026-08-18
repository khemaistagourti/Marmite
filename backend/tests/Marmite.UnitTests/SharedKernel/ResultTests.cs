using Marmite.SharedKernel.Primitives;

namespace Marmite.UnitTests.SharedKernel;

public sealed class ResultTests
{
    [Fact]
    public void Success_ShouldBeSuccessful()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Failure_ShouldContainError()
    {
        var error = new Error(
            "Test.Error",
            "Something went wrong.");

        var result = Result.Failure(error);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public void GenericSuccess_ShouldContainValue()
    {
        var result = Result<string>.Success("Marmite");

        Assert.True(result.IsSuccess);
        Assert.Equal("Marmite", result.Value);
    }

    [Fact]
    public void GenericFailure_ShouldNotAllowValueAccess()
    {
        var error = new Error(
            "Test.Error",
            "Something went wrong.");

        var result = Result<string>.Failure(error);

        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}
