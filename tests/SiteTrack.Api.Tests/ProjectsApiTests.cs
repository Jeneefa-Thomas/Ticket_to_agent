using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Api.Dtos;
using SiteTrack.Api.Models;

namespace SiteTrack.Api.Tests;

public class ProjectsApiTests(SiteTrackApiFactory factory) : IClassFixture<SiteTrackApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetAll_ReturnsSeededProjectsWithIssueCounts()
    {
        var projects = await _client.GetAsync<List<ProjectDto>>("/api/projects");

        Assert.True(projects.Count >= 5);
        var hospital = Assert.Single(projects, p => p.Name == "Harbor Point Medical Center");
        Assert.Equal(ProjectStatus.Active, hospital.Status);
        Assert.Equal($"PRJ-{1000 + hospital.Id}", hospital.Code);
        Assert.Equal(3, hospital.OpenIssues);
        Assert.Equal(1, hospital.CriticalIssues);
    }

    [Fact]
    public async Task GetAll_ListsActiveProjectsBeforeCompletedOnes()
    {
        var projects = await _client.GetAsync<List<ProjectDto>>("/api/projects");

        var statuses = projects.Select(p => p.Status).ToList();
        Assert.Equal(statuses.Order().ToList(), statuses);
    }

    [Fact]
    public async Task Create_WithValidRequest_Returns201InPlanningStatus()
    {
        var response = await _client.PostAsJsonAsync("/api/projects", new
        {
            name = "  Riverside Parking Structure ",
            client = "Riverside Transit",
            location = "Tampa, FL",
            manager = "Ana Silva",
            startDate = "2027-01-15",
            targetCompletion = "2028-03-01",
            budget = 15_000_000,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.ReadAsync<ProjectDto>();
        Assert.Equal("Riverside Parking Structure", created.Name);
        Assert.Equal(ProjectStatus.Planning, created.Status);
        Assert.Equal(0, created.ProgressPercent);
        Assert.Equal(0, created.OpenIssues);
        Assert.Equal($"/api/projects/{created.Id}", response.Headers.Location?.AbsolutePath);

        var fetched = await _client.GetAsync<ProjectDto>($"/api/projects/{created.Id}");
        Assert.Equal(created, fetched);
    }

    [Fact]
    public async Task Create_WithTargetBeforeStart_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/projects", new
        {
            name = "Backwards Project",
            client = "Client",
            location = "Reno, NV",
            manager = "Sam Park",
            startDate = "2027-06-01",
            targetCompletion = "2027-01-01",
            budget = 1_000_000,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Contains("TargetCompletion", problem.Errors.Keys);
    }

    [Fact]
    public async Task Create_WithMissingName_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/projects", new
        {
            name = " ",
            client = "Client",
            location = "Reno, NV",
            manager = "Sam Park",
            startDate = "2027-01-01",
            targetCompletion = "2027-06-01",
            budget = 1_000_000,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Contains("Name", problem.Errors.Keys);
    }

    [Fact]
    public async Task GetById_UnknownProject_Returns404()
    {
        var response = await _client.GetAsync("/api/projects/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_ReturnsPortfolioTotals()
    {
        var dashboard = await _client.GetAsync<DashboardDto>("/api/dashboard");
        var projects = await _client.GetAsync<List<ProjectDto>>("/api/projects");

        Assert.Equal(projects.Count, dashboard.TotalProjects);
        Assert.Equal(projects.Count(p => p.Status == ProjectStatus.Active), dashboard.ActiveProjects);
        Assert.Equal(projects.Sum(p => p.Budget), dashboard.TotalBudget);
        Assert.Equal(projects.Sum(p => p.OpenIssues), dashboard.OpenIssues);
        Assert.Equal(dashboard.OpenIssues, dashboard.OpenIssuesByTrade.Sum(t => t.Open));
        Assert.Equal(Enum.GetValues<Trade>().Length, dashboard.OpenIssuesByTrade.Count);
    }
}
