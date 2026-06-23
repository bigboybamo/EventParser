using System.Net.Http.Json;
using System.Text.Json;
using EventParser.Services;

var apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")
             ?? throw new InvalidOperationException("Set ANTHROPIC_API_KEY first.");

// Swap this for whatever model id you have access to.
var llm = new AnthropicClient(apiKey, model: "claude-sonnet-4-6");
var service = new EventParserService(llm, FindPromptFile());

var message = args.Length > 0
    ? string.Join(' ', args)
    : "let's grab coffee Thursday around 3";

Console.WriteLine($"Input:  {message}");
Console.WriteLine($"Output: {await service.ExtractAsync(message)}");

static string FindPromptFile()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null)
    {
        var candidate = Path.Combine(dir.FullName, "prompts", "extract_event.txt");
        if (File.Exists(candidate)) return candidate;
        dir = dir.Parent;
    }
    throw new FileNotFoundException("Could not locate prompts/extract_event.txt");
}

public sealed class AnthropicClient : ILlmClient
{
    private static readonly HttpClient Http = new() { BaseAddress = new Uri("https://api.anthropic.com") };
    private readonly string _model;

    public AnthropicClient(string apiKey, string model)
    {
        _model = model;
        if (!Http.DefaultRequestHeaders.Contains("x-api-key"))
        {
            Http.DefaultRequestHeaders.Add("x-api-key", apiKey);
            Http.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        }
    }

    public async Task<string> CompleteAsync(string prompt, CancellationToken ct = default)
    {
        var payload = new
        {
            model = _model,
            max_tokens = 512,
            messages = new[] { new { role = "user", content = prompt } }
        };

        var resp = await Http.PostAsJsonAsync("/v1/messages", payload, ct);
        resp.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("content")[0].GetProperty("text").GetString() ?? "";
    }
}
