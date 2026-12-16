using System.Text.Json;

namespace Research;

public static class Commands
{
    public static async Task<int> Run(string[] args)
    {
        try
        {
            switch(args)
            {
                case ["prepare"]: Dataset.Prepare(); Console.WriteLine("Independent datasets verified."); break;
                case ["preflight"]: Runner.Preflight(); break;
                case ["prompts"]:
                    foreach(var p in Prompt.Load().Values) Console.WriteLine($"{p.Id} {p.Version} {p.Hash} {p.Name}");
                    break;
                case ["prompt",var id]: Console.WriteLine(Prompt.Load()[id].Text); break;
                case ["context",var split]:
                    var all=Dataset.Load(split);
                    var engine=new RuleEngine(all);
                    var records=all.Select(t=>(t,rule:split=="historical"?engine.Evaluate(t):Dataset.Rules(all,t)))
                        .Where(x=>x.rule.Decision==Decision.Review)
                        .Select(x=>Dataset.Context(all,x.t,x.rule)).ToArray();
                    Files.Write(Files.At("research","views",split+".json"),records);
                    Console.WriteLine($"{records.Length} Review contexts exported"); break;
                case ["freeze",var name]:
                    var plan=Plan.Create(name,Prompt.Load()); Plan.Freeze(plan);
                    Console.WriteLine("Frozen identity "+Files.Fingerprint(plan)); break;
                case ["run",var experiment]:
                    var library=Prompt.Load();
                    return await Runner.Run(Plan.Create(experiment,library),library);
                case ["demo"]:
                case ["demo",_]:
                    var transactions=Dataset.Load("historical");
                    var row=EvalRunner.Load(EvalRunner.MainPath).Single(r=>r.TransactionId==(args.Length==2?args[1]:"T0018"));
                    var tx=transactions.Single(t=>t.Id==row.TransactionId);
                    Console.WriteLine("SE423 replay | P0 | reconstructed tool context (exact historical calls unavailable)");
                    Console.WriteLine(JsonSerializer.Serialize(Dataset.Context(transactions,tx,new RuleEngine(transactions).Evaluate(tx)),Files.Json));
                    Console.WriteLine(JsonSerializer.Serialize(new {verdict=row.Verdict,reason=row.Reason},Files.Json));
                    break;
                default:
                    Console.WriteLine("Commands: prepare | prompts | prompt ID | preflight | context SPLIT | freeze ID | run ID | demo [historical transaction ID]");
                    return 2;
            }
            return 0;
        }
        catch(Exception ex) when(ex is not OutOfMemoryException)
        {
            Console.Error.WriteLine(ex is InvalidDataException or DailyLimitReachedException ? ex.Message :
                $"Command failed ({ex.GetType().Name}). Check configuration, frozen files and exclusive access.");
            return 1;
        }
    }
}
