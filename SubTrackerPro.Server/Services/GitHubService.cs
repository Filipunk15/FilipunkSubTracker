using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SubTrackerPro.Server.Services;

public interface IGitHubService
{
    Task CreateIssueAsync(string title, string body, List<string>? labels = null);
}

public class GitHubService : IGitHubService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<GitHubService> _logger;

    public GitHubService(HttpClient http, IConfiguration config, ILogger<GitHubService> logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    public async Task CreateIssueAsync(string title, string body, List<string>? labels = null)
    {
        var token = _config["GitHub:Token"];
        var repo = _config["GitHub:Repo"];

        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(repo))
        {
            _logger.LogWarning("GitHub token nebo repo není nakonfigurovaný, issue se nevytvoří.");
            return;
        }

        var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.github.com/repos/{repo}/issues");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.UserAgent.ParseAdd("SubTrackerPro");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        var payload = new { title, body, labels = labels ?? new List<string>() };
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        var response = await _http.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            _logger.LogError("GitHub issue se nepodařilo vytvořit. Status: {Status}, Response: {Response}", response.StatusCode, errorContent);
        }
        else
        {
            _logger.LogInformation("GitHub issue úspěšně vytvořen: {Title}", title);
        }
    }
}