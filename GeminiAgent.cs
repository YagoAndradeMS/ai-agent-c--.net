namespace MafFirstAgent;

using System.Text;
using System.Text.Json;

public class GeminiAgent
{
    private static readonly HttpClient _http = new();

    private readonly string _apiKey;
    private readonly string _model;
    private readonly string _systemPrompt;

    public GeminiAgent(string apiKey, string model, string systemPrompt)
    {
        _apiKey = apiKey;
        _model = model;
        _systemPrompt = systemPrompt;
    }

    public async IAsyncEnumerable<string> SendAsync(string userMessage)
    {
        var url =
            $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:streamGenerateContent?alt=sse&key={_apiKey}";

        var body = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new
                        {
                            text = $"{_systemPrompt}\n\nUsuário: {userMessage}"
                        }
                    }
                }
            }
        };

        var json = JsonSerializer.Serialize(body);
    
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        
        var response = await _http.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead
        );

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();

            Console.WriteLine("===== STATUS =====");
            Console.WriteLine(response.StatusCode);

            Console.WriteLine("===== HEADERS =====");
            Console.WriteLine(response.Headers);

            Console.WriteLine("===== ERROR BODY =====");
            Console.WriteLine(errorContent);

            throw new Exception("Erro na chamada da API Gemini");
        }

        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();

            if (string.IsNullOrWhiteSpace(line))
                continue;

            // SSE vem assim: "data: {...json}"
            if (!line.StartsWith("data: "))
                continue;

            var jsonData = line["data: ".Length..];

            using var doc = JsonDocument.Parse(jsonData);

            var root = doc.RootElement;

            if (!root.TryGetProperty("candidates", out var candidates))
                continue;

            var text = candidates[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            if (!string.IsNullOrEmpty(text))
                yield return text;
        }
    }
}