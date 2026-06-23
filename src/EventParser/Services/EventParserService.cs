namespace EventParser.Services;

public sealed class EventParserService
{
    private readonly ILlmClient _llm;
    private readonly string _promptTemplate;

    public EventParserService(ILlmClient llm, string promptPath)
    {
        _llm = llm;
        _promptTemplate = File.ReadAllText(promptPath);   // load THE prompt at runtime
    }

    public Task<string> ExtractAsync(string message, CancellationToken ct = default)
    {
        var prompt = _promptTemplate.Replace("{{message}}", message);
        return _llm.CompleteAsync(prompt, ct);             // returns raw JSON from the model
    }
}
