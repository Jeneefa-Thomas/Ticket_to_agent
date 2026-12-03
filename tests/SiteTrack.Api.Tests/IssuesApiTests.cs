using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Api.Dtos;
using SiteTrack.Api.Models;

namespace SiteTrack.Api.Tests;

public class IssuesApiTests(SiteTrackApiFactory factory) : IClassFixture<SiteTrackApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetForProject_ListsOpenIssuesFirstBySeverity()
    {
        var projectId = await ProjectIdAsync("Harbor Point Medical Center");

        var issues = await _client.GetAsync<List<IssueDto>>($"/api/projects/{projectId}/issues");

        Assert.Equal(4, issues.Count);
        Assert.Equal(IssuePriority.Critical, issues[0].Priority);
        Assert.Equal(IssueStatus.Resolved, issues[^1].Status);
        Assert.NotNull(issues[^1].ResolvedAt);
    }

    [Fact]
    public async Task GetForProject_UnknownProject_Returns404()
    {
        var response = await _client.GetAsync("/api/projects/999999/issues");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithValidRequest_Returns201AsOpenIssue()
    {
        var projectId = await ProjectIdAsync("Westgate Office Tower");

        var response = await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new
        {
            title = " Exposed rebar at stair landing ",
            location = "Stair 2 · Level 5",
            trade = "Concrete",
            priority = "High",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.ReadAsync<IssueDto>();
        Assert.Equal("Exposed rebar at stair landing", created.Title);
        Assert.Equal(Trade.Concrete, created.Trade);
        Assert.Equal(IssuePriority.High, created.Priority);
        Assert.Equal(IssueStatus.Open, created.Status);
        Assert.Equal(DateTimeKind.Utc, created.CreatedAt.Kind);
        Assert.Null(created.ResolvedAt);
        Assert.Equal($"/api/issues/{created.Id}", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task Create_WithUnknownTrade_Returns400()
    {
        var projectId = await ProjectIdAsync("Westgate Office Tower");

        var response = await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new
        {
            title = "Something",
            location = "Roof",
            trade = "Wizardry",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithBlankTitle_Returns400()
    {
        var projectId = await ProjectIdAsync("Westgate Office Tower");

        var response = await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new { title = "", location = "Roof" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Contains("Title", problem.Errors.Keys);
    }

    [Fact]
    public async Task Create_OnUnknownProject_Returns404()
    {
        var response = await _client.PostAsJsonAsync("/api/projects/999999/issues", new { title = "Leak", location = "Roof" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_ToResolved_SetsResolvedAt_AndReopeningClearsIt()
    {
        var issue = await CreateIssueAsync("Loose handrail");

        var resolved = await (await _client.PutAsJsonAsync($"/api/issues/{issue.Id}", new
        {
            title = issue.Title,
            location = issue.Location,
            trade = "General",
            priority = "Medium",
            status = "Resolved",
        })).ReadAsync<IssueDto>();

        Assert.Equal(IssueStatus.Resolved, resolved.Status);
        Assert.NotNull(resolved.ResolvedAt);

        var reopened = await (await _client.PutAsJsonAsync($"/api/issues/{issue.Id}", new
        {
            title = issue.Title,
            location = issue.Location,
            trade = "General",
            priority = "Medium",
            status = "InProgress",
        })).ReadAsync<IssueDto>();

        Assert.Equal(IssueStatus.InProgress, reopened.Status);
        Assert.Null(reopened.ResolvedAt);
    }

    [Fact]
    public async Task AC1_CreateAndUpdate_WithDueDate_ReturnsItInIssueList()
    {
        var projectId = await ProjectIdAsync("Lakeside Logistics Hub");
        var created = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        var updated = created.AddDays(5);

        var response = await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new
        {
            title = "AC1 due date issue",
            location = "Dock 3",
            dueDate = created.ToString("yyyy-MM-dd"),
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var issue = await response.ReadAsync<IssueDto>();
        Assert.Equal(created, issue.DueDate);

        var put = await _client.PutAsJsonAsync($"/api/issues/{issue.Id}", new
        {
            title = issue.Title,
            location = issue.Location,
            trade = "General",
            priority = "Medium",
            status = "InProgress",
            dueDate = updated.ToString("yyyy-MM-dd"),
        });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(updated, (await put.ReadAsync<IssueDto>()).DueDate);

        var list = await _client.GetAsync<List<IssueDto>>($"/api/projects/{projectId}/issues");
        Assert.Equal(updated, list.Single(i => i.Id == issue.Id).DueDate);
    }

    [Fact]
    public async Task AC1_Create_WithoutDueDate_ReturnsNullDueDate()
    {
        var issue = await CreateIssueAsync("AC1 no due date");

        Assert.Null(issue.DueDate);
        var list = await _client.GetAsync<List<IssueDto>>($"/api/projects/{issue.ProjectId}/issues");
        Assert.Null(list.Single(i => i.Id == issue.Id).DueDate);
    }

    [Fact]
    public async Task AC1_Update_PastDueDate_IsAccepted()
    {
        var issue = await CreateIssueAsync("AC1 overdue update");
        var past = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-3);

        var put = await _client.PutAsJsonAsync($"/api/issues/{issue.Id}", new
        {
            title = issue.Title,
            location = issue.Location,
            trade = "General",
            priority = "Medium",
            status = "Open",
            dueDate = past.ToString("yyyy-MM-dd"),
        });

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(past, (await put.ReadAsync<IssueDto>()).DueDate);
    }

    [Fact]
    public async Task AC2_Create_PastDueDate_Returns400()
    {
        var projectId = await ProjectIdAsync("Westgate Office Tower");
        var yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

        var response = await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new
        {
            title = "Late already",
            location = "Roof",
            dueDate = yesterday.ToString("yyyy-MM-dd"),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Contains("DueDate", problem.Errors.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AC2_Create_TodayDueDate_Returns201()
    {
        var projectId = await ProjectIdAsync("Westgate Office Tower");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var response = await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new
        {
            title = "Due today",
            location = "Roof",
            dueDate = today.ToString("yyyy-MM-dd"),
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(today, (await response.ReadAsync<IssueDto>()).DueDate);
    }

    [Fact]
    public async Task Delete_ExistingIssue_Returns204AndIssueIsGone()
    {
        var issue = await CreateIssueAsync("Temporary issue");

        var response = await _client.DeleteAsync($"/api/issues/{issue.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/issues/{issue.Id}")).StatusCode);
    }

    [Fact]
    public async Task UnknownIssue_Returns404ForGetPutAndDelete()
    {
        const string url = "/api/issues/999999";

        var get = await _client.GetAsync(url);
        var put = await _client.PutAsJsonAsync(url, new { title = "x", location = "y", trade = "General", priority = "Low", status = "Open" });
        var delete = await _client.DeleteAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    private async Task<int> ProjectIdAsync(string name)
    {
        var projects = await _client.GetAsync<List<ProjectDto>>("/api/projects");
        return projects.Single(p => p.Name == name).Id;
    }

    private async Task<IssueDto> CreateIssueAsync(string title)
    {
        var projectId = await ProjectIdAsync("Maple Ridge Elementary School");
        var response = await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new { title, location = "Wing B" });
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<IssueDto>();
    }
}
