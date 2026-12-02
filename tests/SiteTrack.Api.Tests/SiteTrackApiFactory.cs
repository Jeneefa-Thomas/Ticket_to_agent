using System.Data.Common;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SiteTrack.Api.Data;

namespace SiteTrack.Api.Tests;

/// <summary>
/// Hosts the API in memory and swaps the SQLite file database for an in-memory SQLite
/// database that lives as long as the factory (one shared, open connection).
/// </summary>
public class SiteTrackApiFactory : WebApplicationFactory<Program>
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly DbConnection _connection = new SqliteConnection("Data Source=:memory:");

    public SiteTrackApiFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<SiteTrackDbContext>>();
            services.RemoveAll<DbContextOptions<SiteTrackDbContext>>();
            services.AddDbContext<SiteTrackDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}

internal static class HttpExtensions
{
    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(SiteTrackApiFactory.JsonOptions);
        Assert.NotNull(value);
        return value;
    }

    public static async Task<T> GetAsync<T>(this HttpClient client, string url)
    {
        var value = await client.GetFromJsonAsync<T>(url, SiteTrackApiFactory.JsonOptions);
        Assert.NotNull(value);
        return value;
    }
}
