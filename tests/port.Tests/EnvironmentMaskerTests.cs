using System.Text.Json;
using port.Tests.Support;

namespace port.Tests;

public class EnvironmentMaskerTests
{
    [Theory]
    [InlineData("POSTGRES_PASSWORD=hunter2", "POSTGRES_PASSWORD=***")]
    [InlineData("Github_Token=ghp_abc", "Github_Token=***")]
    [InlineData("AWS_SECRET_ACCESS_KEY=abc=def", "AWS_SECRET_ACCESS_KEY=***")]
    [InlineData("ASPNETCORE_ENVIRONMENT=Development", "ASPNETCORE_ENVIRONMENT=Development")]
    [InlineData("API_KEY=", "API_KEY=")]
    [InlineData("STANDALONE", "STANDALONE")]
    [InlineData(
        "ConnectionStrings__Db=Server=db;User Id=app;Password=hunter2;Database=app",
        "ConnectionStrings__Db=Server=db;User Id=app;Password=***;Database=app"
    )]
    [InlineData("URL=postgres://user:hunter2@db/app", "URL=postgres://user:***@db/app")]
    [InlineData("REDIS_URL=redis://:hunter2@cache:6379", "REDIS_URL=redis://:***@cache:6379")]
    [InlineData("URL=https://user@example.com/a", "URL=https://user@example.com/a")]
    [InlineData("URL=http://example.com:8080/a@b", "URL=http://example.com:8080/a@b")]
    public void Masks_secret_values_and_leaves_the_rest(string assignment, string expected)
    {
        Assert.Equal(expected, EnvironmentMasker.MaskAssignment(assignment));
    }

    [Fact]
    public void A_serialised_container_hides_secrets_that_stay_readable_in_memory()
    {
        var container = TestContainers.Create(
            "c1",
            "Db.17",
            "postgres:17",
            environment: ["POSTGRES_PASSWORD=hunter2", "POSTGRES_DB=app"]
        );

        var json = JsonSerializer.Serialize(container);

        Assert.DoesNotContain("hunter2", json, StringComparison.Ordinal);
        Assert.Contains("POSTGRES_PASSWORD=***", json, StringComparison.Ordinal);
        Assert.Contains("POSTGRES_DB=app", json, StringComparison.Ordinal);
        Assert.Equal(["POSTGRES_PASSWORD=hunter2", "POSTGRES_DB=app"], container.Environment);
    }
}
