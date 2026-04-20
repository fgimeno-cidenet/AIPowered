using Microsoft.Extensions.Configuration;
using System.Text;
using System.Text.Json;
using System.Net.Http.Headers;

class Program
{
    static async Task Main(string[] args)
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets<Program>()
            .Build();

        using var client = new HttpClient();

        while (true)
        {
            Console.WriteLine("\n===== AI MENU =====");
            Console.WriteLine("1. Gemini");
            Console.WriteLine("2. OpenAI");
            Console.WriteLine("3. Claude");
            Console.WriteLine("4. Exit");
            Console.Write("Choose an option: ");

            var option = Console.ReadLine();

            if (option == "4")
                break;

            switch (option)
            {
                case "1":
                    await RunGemini(client, config);
                    break;

                case "2":
                    await RunOpenAI(client, config);
                    break;

                case "3":
                    Console.WriteLine("Claude not implemented yet.");
                    break;

                default:
                    Console.WriteLine("Invalid option.");
                    break;
            }
        }
    }

    // ================= GEMINI =================
    static async Task RunGemini(HttpClient client, IConfiguration config)
    {
        var apiKey = config["Gemini:ApiKey"];
        var baseUrl = config["Gemini:BaseUrl"];

        if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(baseUrl))
        {
            Console.WriteLine("Missing Gemini config.");
            return;
        }

        var input = ReadMultilineInput();

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = input }
                    }
                }
            }
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var uriBuilder = new UriBuilder(baseUrl);
        uriBuilder.Query = $"key={apiKey}";
        var url = uriBuilder.ToString();

        var response = await client.PostAsync(url, content);
        var responseString = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine(responseString);
            return;
        }

        using var doc = JsonDocument.Parse(responseString);

        var reply = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        Console.WriteLine("\nGemini Response:");
        Console.WriteLine(reply);
    }

    // ================= OPENAI =================
    static async Task RunOpenAI(HttpClient client, IConfiguration config)
    {
        var apiKey = config["OpenAI:ApiKey"];

        if (string.IsNullOrEmpty(apiKey))
        {
            Console.WriteLine("Missing OpenAI config.");
            return;
        }

        var input = ReadMultilineInput();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", apiKey);

        var requestBody = new
        {
            model = "gpt-4.1",
            messages = new[]
            {
                new { role = "user", content = input }
            }
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await client.PostAsync(
            "https://api.openai.com/v1/chat/completions",
            content
        );

        var responseString = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine(responseString);
            return;
        }

        using var doc = JsonDocument.Parse(responseString);

        var reply = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        Console.WriteLine("\nOpenAI Response:");
        Console.WriteLine(reply);
    }

    // ================= INPUT =================
    static string ReadMultilineInput()
    {
        Console.WriteLine("\nType your text (multi-line):");

        var sb = new StringBuilder();

        while (true)
        {
            Console.Write("> ");
            var line = Console.ReadLine();

            sb.AppendLine(line);

            Console.Write("Finish input? (Y/N): ");
            var answer = Console.ReadLine();

            if (answer?.Trim().ToUpper() == "Y")
                break;
        }

        return sb.ToString();
    }
}