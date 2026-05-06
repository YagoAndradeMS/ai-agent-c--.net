using MafFirstAgent;
using Microsoft.Extensions.Configuration;

var config = new ConfigurationBuilder().
    AddUserSecrets<Program>().
    Build();

var apiKey = config["GoogleAi:ApiKey"];

var agent = new GeminiAgent(
    apiKey,
    model: "gemini-2.5-flash-lite",
    systemPrompt: """
                  You are a C# and .NET instructor.
                  Your answer is technical, precise, didactic, and encouraging.
                  ALWAYS answer in Brazilian Portuguese.
                  """
);

await foreach (var token in agent.SendAsync(userMessage: "https://github.com/YagoAndradeMS/users-crud-java"))
{
    Console.Write(token);   
}
