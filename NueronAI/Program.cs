using System.Net.Http.Json;

internal static class Program
{
    private static async Task Main()
    {
        Console.Title = "NueronAI Search Console";

        WriteBanner();

        while (true)
        {
            Console.Write("\nAsk something (`exit` to quit): ");
            var question = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(question))
            {
                Console.WriteLine("Please type a question first.");
                continue;
            }

            if (question.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Closing search console.");
                break;
            }

            Console.WriteLine($"\nSearching for: {question}");
            var answer = await SearchForAnswerAsync(question);

            Console.WriteLine();
            Console.WriteLine(answer);
        }
    }

    private static void WriteBanner()
    {
        Console.WriteLine("NueronAI Console Search");
        Console.WriteLine("Type a question and the app will try to answer it in the terminal.");
    }

    private static async Task<string> SearchForAnswerAsync(string question)
    {
        var encodedQuestion = Uri.EscapeDataString(question);
        var requestUrl = $"https://api.duckduckgo.com/?q={encodedQuestion}&format=json&no_html=1&skip_disambig=1";

        try
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("NueronAIConsole/1.0");

            var response = await httpClient.GetAsync(requestUrl);
            response.EnsureSuccessStatusCode();

            var payload = await response.Content.ReadFromJsonAsync<DuckDuckGoResponse>();
            if (payload is null)
            {
                return "I couldn't read a response from the search service.";
            }

            if (!string.IsNullOrWhiteSpace(payload.AbstractText))
            {
                return payload.AbstractText;
            }

            if (!string.IsNullOrWhiteSpace(payload.Answer))
            {
                return payload.Answer;
            }

            if (!string.IsNullOrWhiteSpace(payload.Heading) && payload.RelatedTopics.Count > 0)
            {
                var firstTopic = FindFirstTopicText(payload.RelatedTopics);
                if (!string.IsNullOrWhiteSpace(firstTopic))
                {
                    return $"{payload.Heading}: {firstTopic}";
                }
            }

            return "I couldn't find a short direct answer for that question.";
        }
        catch (Exception ex)
        {
            return $"Search failed: {ex.Message}";
        }
    }

    private static string? FindFirstTopicText(List<DuckDuckGoTopic> topics)
    {
        foreach (var topic in topics)
        {
            if (!string.IsNullOrWhiteSpace(topic.Text))
            {
                return topic.Text;
            }

            if (topic.Topics.Count > 0)
            {
                var nestedText = FindFirstTopicText(topic.Topics);
                if (!string.IsNullOrWhiteSpace(nestedText))
                {
                    return nestedText;
                }
            }
        }

        return null;
    }
}

internal sealed class DuckDuckGoResponse
{
    public string AbstractText { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public string Heading { get; set; } = string.Empty;
    public List<DuckDuckGoTopic> RelatedTopics { get; set; } = [];
}

internal sealed class DuckDuckGoTopic
{
    public string Text { get; set; } = string.Empty;
    public List<DuckDuckGoTopic> Topics { get; set; } = [];
}
