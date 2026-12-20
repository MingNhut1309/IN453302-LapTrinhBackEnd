using System.Net;
using System.Net.Http.Json;
using EduHub.MiniApi.Tests.Support;

namespace EduHub.MiniApi.Tests.Integration;

/// <summary>3.2: integration tests through HTTP with ApiFactory (no real PostgreSQL or Redis).</summary>
public class ApiTests
{
    private static HttpRequestMessage Preflight(string origin) =>
        new(HttpMethod.Options, "/api/v1/courses/1/registrations")
        {
            Headers =
            {
                { "Origin", origin },
                { "Access-Control-Request-Method", "POST" },
                { "Access-Control-Request-Headers", "content-type" },
            },
        };

    [Fact]
    public async Task GetCourses_HaiLanLienTiep_LanDauMissLanSauHitVaChiQueryDbMotLan()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var first = await client.GetAsync("/api/v1/courses");
        var second = await client.GetAsync("/api/v1/courses");

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("MISS", first.Headers.GetValues("X-Cache").Single());
        Assert.Equal("HIT", second.Headers.GetValues("X-Cache").Single());
        Assert.Equal(1, factory.Repository.CoursesQueryCount);
    }

    [Fact]
    public async Task PostRegistration_ThanhCong_XoaCacheVaGetSauLaMiss()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        var before = await client.GetFromJsonAsync<List<CourseDto>>("/api/v1/courses");

        // Act
        var post = await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 5 });
        var after = await client.GetAsync("/api/v1/courses");

        // Assert
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        Assert.Equal("MISS", after.Headers.GetValues("X-Cache").Single());
        var courses = await after.Content.ReadFromJsonAsync<List<CourseDto>>();
        Assert.Equal(before!.Single(c => c.Id == 4).Registered + 1, courses!.Single(c => c.Id == 4).Registered);
    }

    [Fact]
    public async Task PostRegistration_KhoaDaDay_Tra409ProblemJson()
    {
        // Arrange: khoá 4 có sức chứa 2
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 1 });
        await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 2 });

        // Act
        var third = await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 3 });

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, third.StatusCode);
        Assert.Equal("application/problem+json", third.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task PatchRegistration_ThanhCong_XoaCacheVaGetSauLaMiss()
    {
        // Arrange: warm cache, then update registration 2 (pending -> confirmed)
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        await client.GetAsync("/api/v1/courses");

        // Act
        var patch = await client.PatchAsJsonAsync("/api/v1/registrations/2", new { status = "confirmed" });
        var after = await client.GetAsync("/api/v1/courses");

        // Assert
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);
        Assert.Equal("MISS", after.Headers.GetValues("X-Cache").Single());
    }

    [Fact]
    public async Task Preflight_OriginChoPhep_CoAllowOrigin()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var res = await client.SendAsync(Preflight("http://localhost:5173"));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        Assert.Equal("http://localhost:5173", res.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("POST", res.Headers.GetValues("Access-Control-Allow-Methods").Single());
    }

    [Fact]
    public async Task Preflight_OriginLa_KhongCoAllowOrigin()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var res = await client.SendAsync(Preflight("http://evil.example"));

        // Assert
        Assert.False(res.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task PostRegistration_VuotHanMuc_Tra429ProblemJson()
    {
        // Arrange: limit is 5 requests / 60s
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        for (var i = 0; i < 5; i++)
            await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { memberId = 5 });

        // Act
        var sixth = await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { memberId = 5 });

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
        Assert.Equal("application/problem+json", sixth.Content.Headers.ContentType?.MediaType);
        var problem = await sixth.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.Equal("429", problem!["status"].ToString());
    }
}
