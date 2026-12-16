using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;

namespace Research;

public record Receipt(string Tool, object? Value);
public record Finding(string? Verdict, string? Reason, bool? JsonValid, bool? SchemaValid, string? Failure);
public record Outcome(Finding Finding, List<Receipt> Evidence, int ToolCalls, long Milliseconds);
public class ProviderFailure(string category, TimeSpan? retryAfter = null) : Exception(category)
{
    public TimeSpan? RetryAfter => retryAfter;
}
public static class Investigation
{
    public static Finding Parse(string? final)
    {
        if (final is null) return new(null,null,false,false,"invalid-json");
        try
        {
            using var doc = JsonDocument.Parse(final);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.EnumerateObject().Count()==2 &&
                root.TryGetProperty("verdict",out var verdict) && verdict.ValueKind == JsonValueKind.String &&
                verdict.GetString() is "Approve" or "Reject" or "Uncertain" &&
                root.TryGetProperty("reason",out var reason) && reason.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(reason.GetString()) &&
                !reason.GetString()!.Contains("<think", StringComparison.OrdinalIgnoreCase))
                return new(verdict.GetString(),reason.GetString(),true,true,null);
            return new(null,null,true,false,"invalid-schema");
        }
        catch (JsonException) { return new(null,null,false,false,"invalid-json"); }
    }

    public static async Task<Outcome> Run(Prompt prompt, Transaction tx, RuleResult rule, FraudTools tools,
        Func<object, Task<JsonObject>> send)
    {
        var watch = Stopwatch.StartNew();
        var evidence = new List<Receipt>();
        int calls = 0;
        Outcome End(Finding f) => new(f,evidence,calls,watch.ElapsedMilliseconds);
        Outcome Fail(string kind) => End(new(null,null,null,null,kind));
        var messages = new List<object>
        {
            new {role="system",content=prompt.Text},
            new {role="user",content=JsonSerializer.Serialize(Dataset.Input(tx,rule),Files.Json)}
        };
        var functions = new[]{"GetCardStatistics","GetCardHistory","GetCountryRisk"}.ToDictionary(n=>n,
            n=>AIFunctionFactory.Create(typeof(FraudTools).GetMethod(n)!,tools));
        var schemas = functions.Values.Select(f=>new {type="function",function=new {name=f.Name,
            description=f.Description,parameters=f.JsonSchema}}).ToArray();
        for(int round=0; round<=Plan.MaxRounds; round++)
        {
            JsonObject reply;
            try { reply = await send(new {model=Plan.Model,messages,temperature=0,tools=schemas,stream=false}); }
            catch (ProviderFailure ex) { return Fail(ex.Message); }
            catch (HttpRequestException) { return Fail("network"); }
            catch (TaskCanceledException) { return Fail("timeout"); }
            catch (DailyLimitReachedException) { return Fail("daily-limit"); }
            catch (JsonException) { return Fail("provider-protocol"); }
            if (reply["choices"] is not JsonArray choices || choices.Count!=1 || choices[0]?["message"] is not JsonObject message)
                return Fail("provider-protocol");
            var finish = (string?)choices[0]?["finish_reason"];
            if (message["tool_calls"] is not JsonArray requests || requests.Count==0)
                return finish=="stop" ? End(Parse((string?)message["content"])) : Fail("incomplete-response");
            if (round==Plan.MaxRounds) return Fail("tool-round-limit");
            // Forward only the tool call envelope. Reasoning fields are never logged or persisted.
            messages.Add(new {role="assistant",content=(string?)null,tool_calls=requests});
            foreach(var request in requests)
            {
                calls++;
                string? name = (string?)request?["function"]?["name"];
                if (name is null || !functions.TryGetValue(name,out var function)) return Fail("unknown-tool");
                try
                {
                    var args = JsonSerializer.Deserialize<Dictionary<string,JsonElement>>((string?)request?["function"]?["arguments"] ?? "{}")
                        ?? throw new JsonException();
                    if (name=="GetCountryRisk" && (!args.TryGetValue("country",out var code) ||
                        code.ValueKind!=JsonValueKind.String || !System.Text.RegularExpressions.Regex.IsMatch(
                            code.GetString()!, @"\A[A-Za-z]{2}\z"))) return Fail("tool-error");
                    var supplied = new AIFunctionArguments(args.ToDictionary(a=>a.Key,a=>(object?)a.Value));
                    var value = await function.InvokeAsync(supplied);
                    var payload = JsonSerializer.SerializeToElement(value,Files.Json);
                    if (payload.ValueKind == JsonValueKind.Object && payload.TryGetProperty("error",out var error) && error.ValueKind != JsonValueKind.Null)
                        return Fail("tool-error");
                    evidence.Add(new(name,payload));
                    messages.Add(new {role="tool",tool_call_id=(string?)request?["id"],content=payload.GetRawText()});
                }
                catch(Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
                { return Fail("tool-error"); }
            }
        }
        return Fail("tool-round-limit");
    }

    public static async Task<JsonObject> Send(HttpClient client, Settings settings, object body, Action count)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,Plan.Endpoint+"/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer",settings.ApiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(body,Files.Json),Encoding.UTF8,"application/json");
        count();
        using var response = await client.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var retry = response.Headers.RetryAfter;
            throw new ProviderFailure("http-"+(int)response.StatusCode,
                retry?.Delta ?? (retry?.Date-DateTimeOffset.UtcNow));
        }
        return JsonNode.Parse(await response.Content.ReadAsStringAsync()) as JsonObject
            ?? throw new ProviderFailure("provider-protocol");
    }
}
