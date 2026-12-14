// LLM ile tool-calling döngüsünü yürüten agent: işlemi inceler ve AgentVerdict döner.
// Pipeline: ham LLM client -> RequestCounter -> function invocation (tool döngüsü).

using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text.Json;
using Microsoft.Extensions.AI;
using OpenAI;

public class FraudAgent
{
    const int MaxIterations = 6;
    const int MaxRetries = 3;
    static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(20);
    static readonly string[] ValidVerdicts = { "Approve", "Reject", "Uncertain" };
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    record ModelOutput(string? Verdict, string? Reason);

    readonly RequestCounter counter;
    readonly IChatClient client;
    int toolCalls;

    public FraudAgent(Settings settings)
    {
        // OpenAI uyumlu uç nokta; SDK'nın kendi yeniden denemesi kapalı (denemeleri biz yönetiyoruz ve sayıyoruz)
        var options = new OpenAIClientOptions
        {
            Endpoint = new Uri(settings.BaseUrl),
            NetworkTimeout = TimeSpan.FromSeconds(120),
            RetryPolicy = new ClientRetryPolicy(0)
        };
        IChatClient raw = new OpenAIClient(new ApiKeyCredential(settings.ApiKey), options)
            .GetChatClient(settings.Model).AsIChatClient();

        // Sayaç, function invocation katmanının ALTINDA: tool döngüsündeki ara istekler de sayılır
        counter = new RequestCounter(raw, settings.DailyLimit, Path.Combine(Settings.FindRoot(), "data", "api_usage.json"));
        client = new ChatClientBuilder(counter)
            .UseFunctionInvocation(configure: c =>
            {
                c.MaximumIterationsPerRequest = MaxIterations;
                // Her tool çağrısını ekrana yaz ve say
                c.FunctionInvoker = (context, ct) =>
                {
                    toolCalls++;
                    Console.WriteLine($"  -> tool: {context.Function.Name}");
                    return context.Function.InvokeAsync(context.Arguments, ct);
                };
            })
            .Build();
    }

    // Bu agent ile bugüne kadar harcanan toplam istek sayısı (işlem başına farkı Program hesaplar)
    public int RequestCount => counter.Count;

    // Modelin cevabında <think> bloğu görülen yanıt sayısı (rapor için)
    public int ThinkResponses { get; private set; }

    public async Task<AgentVerdict> InvestigateAsync(Transaction tx, RuleResult ruleResult, FraudTools tools)
    {
        // GroundTruth ve IsAmbiguous bilerek gönderilmez
        var userMessage = $"Transaction: Id={tx.Id}, CardId={tx.CardId}, Amount={tx.Amount} TL, Country={tx.Country}, " +
                          $"MerchantCategory={tx.MerchantCategory}, Timestamp={tx.Timestamp:yyyy-MM-dd HH:mm}\n" +
                          $"Triggered rules: {string.Join(", ", ruleResult.TriggeredRules)}";
        var messages = new List<ChatMessage> { new(ChatRole.System, SystemPrompt.Text), new(ChatRole.User, userMessage) };

        var chatOptions = new ChatOptions
        {
            Temperature = 0,
            Tools = new[] { nameof(FraudTools.GetCardHistory), nameof(FraudTools.GetCardStatistics), nameof(FraudTools.GetCountryRisk) }
                .Select(name => (AITool)AIFunctionFactory.Create(typeof(FraudTools).GetMethod(name)!, tools)).ToList()
        };

        for (int attempt = 1; ; attempt++)
        {
            toolCalls = 0;
            try
            {
                var response = await client.GetResponseAsync(messages, chatOptions);
                // Iterasyon sınırı aşılırsa son mesaj cevapsız tool çağrısı olarak kalır
                if (response.Messages.LastOrDefault()?.Contents.OfType<FunctionCallContent>().Any() == true)
                    return Make("Uncertain", "Tool-call iteration limit exceeded");
                return Parse(response.Text);
            }
            catch (DailyLimitReachedException) { throw; }   // menü anlaşılır mesajla gösterir
            catch (Exception ex)
            {
                // Sadece geçici hatalar (429 kota, 5xx, ağ) tekrar denenir
                bool retryable = ex is ClientResultException { Status: 429 or >= 500 } or HttpRequestException;
                if (!retryable || attempt > MaxRetries)
                    {
                    // Hata özetine API'nin cevap gövdesi de eklenir (teşhis için)
                    var body = (ex as ClientResultException)?.GetRawResponse()?.Content.ToString();
                    var error = $"API error: {Shorten(ex.Message + " " + body)}";
                    var failed = Make("Uncertain", error);
                    failed.Error = error;
                    return failed;
                }
                Console.WriteLine($"  API error, retrying in {RetryDelay.TotalSeconds}s ({attempt}/{MaxRetries})...");
                await Task.Delay(RetryDelay);
            }
        }
    }

    // Modelin JSON cevabını doğrular; bozuksa veya verdict geçersizse Uncertain döner
    AgentVerdict Parse(string text)
    {
        try
        {
            // Akıl yürütme modeli: <think> bloğunu (varsa) at; ```json çitleri süslü parantez aramasıyla zaten elenir
            int think = text.LastIndexOf("</think>");
            if (text.Contains("<think>") || think >= 0) ThinkResponses++;
            if (think >= 0) text = text[(think + "</think>".Length)..];
            int start = text.IndexOf('{'), end = text.LastIndexOf('}');
            var output = JsonSerializer.Deserialize<ModelOutput>(text[start..(end + 1)], Json);
            if (output?.Verdict is { } v && ValidVerdicts.Contains(v) && !string.IsNullOrWhiteSpace(output.Reason))
                return Make(v, output.Reason);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentOutOfRangeException) { }
        return Make("Uncertain", "Invalid model output");
    }

    AgentVerdict Make(string verdict, string reason) =>
        new() { Verdict = verdict, Reason = reason, ToolCallCount = toolCalls };

    static string Shorten(string s) => s.Length <= 400 ? s : s[..400] + "...";
}
