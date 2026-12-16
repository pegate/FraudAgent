using System.Text.Json;
using System.Text.Json.Nodes;

namespace Research;

public record Attempt(string State, int Requests, string? Failure, DateTimeOffset? RetryAt, Outcome? Partial = null);
public record Trial(string Identity, Slot Slot, Condition Condition, object Input, string Truth, bool Ambiguous,
                    Outcome Outcome, int Requests, List<Attempt> Attempts);
public static class Runner
{
    public static string Runs => Files.At("research","runs");
    public static Settings CheckedSettings()
    {
        var settings=Settings.Load() ?? throw new InvalidDataException("Configuration missing");
        if (settings.BaseUrl.TrimEnd('/')!=Plan.Endpoint || settings.Model!=Plan.Model)
            throw new InvalidDataException("Configured provider or model differs from the NVIDIA study configuration");
        return settings;
    }
    public static string UsagePath => Files.At("data","api_usage.json");
    public static int Ceiling(int configured)
    {
        string? value=Environment.GetEnvironmentVariable("SE421_PROVIDER_DAILY_LIMIT");
        if(value is null) return Math.Min(750,configured);
        if(!int.TryParse(value,out int provider) || provider<1)
            throw new InvalidDataException("Invalid provider daily ceiling");
        return Math.Min(provider,Math.Min(configured,750));
    }
    public static void Preflight()
    {
        var s=CheckedSettings();
        Console.WriteLine($"Endpoint {Plan.Endpoint}\nModel {s.Model}\nConfigured daily limit {s.DailyLimit}; research ceiling {Ceiling(s.DailyLimit)}; used today {DailyUsage.Current(UsagePath)}");
    }
    public static Trial? Existing(string path,string identity,Slot slot,Condition condition)
    {
        if (!File.Exists(path)) return null;
        var result=Files.Read<Trial>(path);
        if(result.Identity!=identity || result.Slot!=slot || result.Condition!=condition ||
           result.Requests!=result.Attempts.Sum(a=>a.Requests) || result.Attempts.Count==0 ||
           result.Outcome.Finding is null || result.Attempts[^1].State!="finished")
            throw new InvalidDataException("Checkpoint identity or contents invalid");
        return result;
    }
    public static async Task<int> Run(Manifest plan,Dictionary<string,Prompt> library)
    {
        Plan.Verify(plan);
        using var gate=Files.Lock(Path.Combine(Runs,"experiment.lock"));
        bool pilot=plan.Design.Dataset=="development";
        if(!pilot)
        {
            // The archived pilot may precede a documented refinement. Check its own frozen identity.
            var frozen=Files.Read<Manifest>(Plan.PathFor("pilot"));
            var pilotIdentity=Files.Fingerprint(frozen);
            if (frozen.Design.Dataset!="development" || !Plan.Schedule(frozen).All(s=>
                Existing(ResultPath(frozen,s),pilotIdentity,s,frozen.Conditions.Single(c=>c.Id==s.Prompt))
                is {Outcome.Finding.SchemaValid:true,Outcome.ToolCalls:>0}))
                throw new InvalidDataException("A completed development pilot with tool use is required");
        }
        var settings=CheckedSettings();
        int daily=Ceiling(settings.DailyLimit);
        var all=Dataset.Load(plan.Design.Dataset);
        string identity=Files.Fingerprint(plan);
        using var http=new HttpClient(new HttpClientHandler {AllowAutoRedirect=false,UseCookies=false}) {Timeout=TimeSpan.FromSeconds(120)};
        int total=plan.Cases.Length*plan.Conditions.Length*plan.Design.Repetitions, index=0;
        foreach(var slot in Plan.Schedule(plan))
        {
            index++;
            var prompt=library[slot.Prompt];
            var condition=plan.Conditions.Single(c=>c.Id==slot.Prompt);
            string path=ResultPath(plan,slot);
            if(Existing(path,identity,slot,condition)!=null) continue;
            string journal=Path.ChangeExtension(path,pilot?".pilot-attempts":".attempts");
            var attempts=File.Exists(journal)?Files.Read<List<Attempt>>(journal):[];
            if(attempts.LastOrDefault()?.RetryAt>DateTimeOffset.UtcNow)
            { Console.WriteLine("Provider cooldown until "+attempts[^1].RetryAt); return 3; }
            int usedPilot=pilot?Directory.EnumerateFiles(Runs,"*.pilot-attempts",SearchOption.AllDirectories)
                .Sum(f=>Files.Read<List<Attempt>>(f).Sum(a=>a.Requests)):0;
            int reserve=Plan.MaxRounds+1;
            if(DailyUsage.Current(UsagePath)+reserve>daily || (pilot && usedPilot+reserve>40))
            { Console.WriteLine("Paused before case: remaining request budget is below the case reserve."); return 3; }
            if(attempts.LastOrDefault()?.State=="active")
                attempts[^1]=attempts[^1] with {State="interrupted",Failure="interrupted"};
            attempts.Add(new("active",0,null,null));
            void Save() => Files.Write(journal,attempts);
            Save();
            void Charge()
            {
                // Journal first. A crash between reservation and dispatch conservatively consumes capacity.
                attempts[^1]=attempts[^1] with {Requests=attempts[^1].Requests+1};
                Save();
                DailyUsage.Charge(UsagePath,daily);
            }
            DateTimeOffset? cooldown=null;
            async Task<JsonObject> Send(object body)
            {
                try {return await Investigation.Send(http,settings,body,Charge);}
                catch(ProviderFailure e)
                {
                    if (e.Message=="http-429" || e.RetryAfter.HasValue)
                        cooldown=DateTimeOffset.UtcNow+(e.RetryAfter??TimeSpan.FromMinutes(5));
                    throw;
                }
            }
            var t=all.Single(t=>t.Id==slot.Id);
            var rule=Dataset.Rules(all,t);
            Console.WriteLine($"[{index}/{total}] {slot.Id} {slot.Prompt} repetition {slot.Repetition}");
            var result=await Investigation.Run(prompt,t,rule,new FraudTools(all,t),Send);
            string? failure=result.Finding.Failure;
            bool pause=failure is "network" or "timeout" or "daily-limit" or "provider-protocol" || failure?.StartsWith("http-")==true;
            attempts[^1]=attempts[^1] with {State=pause?"paused":"finished",Failure=failure,RetryAt=cooldown,Partial=pause?result:null};
            if(!pause)
            {
                var row=new Trial(identity,slot,condition,Dataset.Input(t,rule),t.GroundTruth.ToString(),t.IsAmbiguous,
                    result,attempts.Sum(a=>a.Requests),attempts);
                Files.Write(path,row,false);
            }
            Save();
            Console.WriteLine($"{result.Finding.Verdict??failure}; {attempts[^1].Requests} request(s)");
            if(pause) return 3;
            await Task.Delay(1500);
        }
        return 0;
    }
    public static string ResultPath(Manifest p,Slot s) => Path.Combine(Runs,p.Design.Id,Files.Fingerprint(p),
        s.Prompt,$"r{s.Repetition}",Files.Slug(s.Id)+".json");
}
