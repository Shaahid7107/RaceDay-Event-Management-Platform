using System.Diagnostics.CodeAnalysis;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDayAPI.Data;
using RaceDayAPI.Helpers;

namespace RaceDayAPI.Tests;

public class MockHttpSession : ISession
{
    private readonly Dictionary<string, byte[]> _store = new();
    public string Id => "TestSessionId";
    public bool IsAvailable => true;
    public IEnumerable<string> Keys => _store.Keys;

    public void Clear() => _store.Clear();
    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void Remove(string key) => _store.Remove(key);
    public void Set(string key, byte[] value) => _store[key] = value;
    public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value) => _store.TryGetValue(key, out value);
}

public static class TestHelper
{
    public static RaceDayDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<RaceDayDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new RaceDayDbContext(options);
        DbSeeder.Seed(context);
        return context;
    }

    public static void AttachSession(ControllerBase controller, int? userId = null, string? role = null)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Session = new MockHttpSession();

        if (userId.HasValue && !string.IsNullOrEmpty(role))
        {
            SessionAuthHelper.SetUserSession(httpContext, userId.Value, role);
        }

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
    }
}