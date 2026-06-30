using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

// La API Key se lee desde la variable de entorno GLM_API_KEY (no la pongas en el código).
// PowerShell:  $env:GLM_API_KEY = "TU_API_KEY"
var apiKey = Environment.GetEnvironmentVariable("GLM_API_KEY")
    ?? throw new InvalidOperationException(
        "Falta la API Key. Define la variable de entorno GLM_API_KEY antes de ejecutar.");

var request = new ChatRequest(
    "glm-5.2",
    new[]
    {
        new Message("system", "Eres un asistente útil."),
        new Message("user", "Preséntate.")
    });

using var client = new HttpClient();

client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", apiKey);

var json = JsonSerializer.Serialize(request);

var response = await client.PostAsync(
    "https://api-ap-southeast-1.modelarts-maas.com/v2/chat/completions",
    new StringContent(json, Encoding.UTF8, "application/json"));

response.EnsureSuccessStatusCode();

var responseJson = await response.Content.ReadAsStringAsync();

Console.WriteLine(responseJson);

var result = JsonSerializer.Deserialize<ChatResponse>(
    responseJson,
    new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    });

Console.WriteLine(result?.choices?.FirstOrDefault()?.message?.content);


public record Message(string role, string content);

public record ChatRequest(
    string model,
    IEnumerable<Message> messages);

public record ChatResponse(
    List<Choice> choices);

public record Choice(
    AssistantMessage message);

public record AssistantMessage(
    string role,
    string content);

