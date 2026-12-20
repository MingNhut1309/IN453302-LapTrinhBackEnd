using System.Text.Json;
using EduHub.MiniApi.Data;
using Microsoft.Extensions.Caching.Distributed;

namespace EduHub.MiniApi.Caching;

/// <summary>Result of a cached read: the data plus whether it came from the cache (HIT) or the database (MISS).</summary>
public record CourseListResult(IReadOnlyList<CourseDto> Courses, bool FromCache);

/// <summary>
/// Cache-aside for the course list (slide "Cache danh sách khoá học EduHub").
/// Program.cs registers this class; it receives the repository, the cache and a logger.
/// </summary>
public sealed class CourseService(IEduHubRepository repo, IDistributedCache cache, ILogger<CourseService> logger)
{
    // Real key in Redis: "eduhub:courses:list" (with InstanceName = "eduhub:").
    public const string ListKey = "courses:list";

    public static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);

    public async Task<CourseListResult> GetCoursesAsync(CancellationToken ct = default)
    {
        var cacheAvailable = true;
        try
        {
            var json = await cache.GetStringAsync(ListKey, ct);
            if (json is not null)
                return new CourseListResult(JsonSerializer.Deserialize<List<CourseDto>>(json)!, FromCache: true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Cache read failed for {Key}; falling back to the database", ListKey);
            cacheAvailable = false;
        }

        var courses = await repo.GetCoursesAsync(ct);
        if (!cacheAvailable)
            return new CourseListResult(courses, FromCache: false);

        try
        {
            await cache.SetStringAsync(ListKey, JsonSerializer.Serialize(courses),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Ttl }, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Cache write failed for {Key}", ListKey);
        }

        return new CourseListResult(courses, FromCache: false);
    }

    public async Task InvalidateAsync(CancellationToken ct = default)
    {
        try
        {
            await cache.RemoveAsync(ListKey, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Cache invalidation failed for {Key}; stale data expires after {Ttl}", ListKey, Ttl);
        }
    }
}
