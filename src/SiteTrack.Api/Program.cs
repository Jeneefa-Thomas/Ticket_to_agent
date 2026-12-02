using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Api.Data;
using SiteTrack.Api.Services;

const string WebAppCorsPolicy = "WebApp";

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<SiteTrackDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("SiteTrack")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IIssueService, IssueService>();

builder.Services.AddCors(options =>
    options.AddPolicy(WebAppCorsPolicy, policy => policy
        .WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SiteTrackDbContext>();
    SeedData.Initialize(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());
}

if (app.Environment.IsDevelopment())
{
    app.UseCors(WebAppCorsPolicy);
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapControllers();

app.Run();

public partial class Program { }
