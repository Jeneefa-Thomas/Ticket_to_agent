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
    public async Task AC1_CreateAndUpdate_WithDueDate_ReturnsItInIssueList()
    {
        var projectId = await ProjectIdAsync("Westgate Office Tower");
        var due = Today().AddDays(10);
        var newDue = Today().AddDays(20);

        var createResponse = await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new
        {
            title = "AC1 issue with due date",
            location = "Level 4",
            dueDate = due.ToString("yyyy-MM-dd"),
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.ReadAsync<IssueDto>();
        Assert.Equal(due, created.DueDate);

        var withoutDue = await (await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new
        {
            title = "AC1 issue without due date",
            location = "Level 4",
        })).ReadAsync<IssueDto>();
        Assert.Null(withoutDue.DueDate);

        var updated = await (await _client.PutAsJsonAsync($"/api/issues/{created.Id}", new
        {
            title = created.Title,
            location = created.Location,
            trade = "General",
            priority = "Medium",
            status = "InProgress",
            dueDate = newDue.ToString("yyyy-MM-dd"),
        })).ReadAsync<IssueDto>();
        Assert.Equal(newDue, updated.DueDate);

        var list = await _client.GetAsync<List<IssueDto>>($"/api/projects/{projectId}/issues");
        Assert.Equal(newDue, list.Single(i => i.Id == created.Id).DueDate);
        Assert.Null(list.Single(i => i.Id == withoutDue.Id).DueDate);
    }

    [Fact]
    public async Task AC1_Update_WithoutDueDate_ClearsIt()
    {
        var projectId = await ProjectIdAsync("Westgate Office Tower");
        var created = await (await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new
        {
            title = "AC1 issue to clear",
            location = "Level 4",
            dueDate = Today().AddDays(3).ToString("yyyy-MM-dd"),
        })).ReadAsync<IssueDto>();

        var updated = await (await _client.PutAsJsonAsync($"/api/issues/{created.Id}", new
        {
            title = created.Title,
            location = created.Location,
            trade = "General",
            priority = "Medium",
            status = "Open",
        })).ReadAsync<IssueDto>();

        Assert.Null(updated.DueDate);
    }

    [Fact]
    public async Task AC2_PastDueDate_Returns400()
    {
        var projectId = await ProjectIdAsync("Westgate Office Tower");

        var response = await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new
        {
            title = "AC2 late issue",
            location = "Level 4",
            dueDate = Today().AddDays(-1).ToString("yyyy-MM-dd"),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Contains("DueDate", problem.Errors.Keys);
    }

    [Fact]
    public async Task AC2_DueDateToday_IsAccepted()
    {
        var projectId = await ProjectIdAsync("Westgate Office Tower");

        var response = await _client.PostAsJsonAsync($"/api/projects/{projectId}/issues", new
        {
            title = "AC2 due today",
            location = "Level 4",
            dueDate = Today().ToString("yyyy-MM-dd"),
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task AC2_Update_WithPastDueDate_IsAccepted()
    {
        var issue = await CreateIssueAsync("AC2 overdue update");

        var response = await _client.PutAsJsonAsync($"/api/issues/{issue.Id}", new
        {
            title = issue.Title,
            location = issue.Location,
            trade = "General",
            priority = "Medium",
            status = "Open",
            dueDate = Today().AddDays(-5).ToString("yyyy-MM-dd"),
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Today().AddDays(-5), (await response.ReadAsync<IssueDto>()).DueDate);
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

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow);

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
