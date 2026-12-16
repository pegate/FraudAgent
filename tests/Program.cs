using System.Text.Json;
using System.Text.Json.Nodes;
using Research;

int passed=0;
void Check(bool ok,string name)
{
    if(!ok) throw new Exception(name);
    Console.WriteLine("PASS "+name);
    passed++;
}
void Throws<T>(Action action,string name) where T:Exception
{
    try {action();} catch(T) {Check(true,name);return;}
    throw new Exception("Expected "+typeof(T).Name+": "+name);
}
var library=Prompt.Load();
Check(library.Count==14 && library.Values.Select(p=>p.Hash).Distinct().Count()==14,"unique prompt identities");
Check(library["P0"].Text==SystemPrompt.Text && Files.Digest(SystemPrompt.Text)=="c4b358bac920ad9fe11dd4c5674b8c8d1da3f93001fed0cc8bd351cb43474d4c","immutable compiled reference");
Check(library["P3"].Text.StartsWith(library["P2"].Text+"\n\n") && library["P4"].Text.StartsWith(library["P2"].Text+"\n\n"),"common controlled core");
var currency=File.ReadAllText(Files.At("research","prompts","currency-main.txt"));
Check(Enumerable.Range(0,7).All(i=>library[$"M{i}"].Text.EndsWith(currency,StringComparison.Ordinal)),"identical main-study currency context");
Check(library["M3"].Text.Contains("Current 2900 TL in Nigeria") && !library["M3"].Text.Contains("9400 TL"),"new few-shot example version");
var exampleTime=new DateTime(2026,1,20,12,0,0);
Transaction Example(string id,decimal amount,string country,int daysAgo=0)=>new(){Id=id,CardId="example-card",Amount=amount,Country=country,MerchantCategory="Grocery",Timestamp=exampleTime.AddDays(-daysAgo)};
var examples=new[]{
    new[]{Example("approve",715,"ES"),Example("a1",699,"ES",2),Example("a2",738,"ES",4)},
    new[]{Example("reject",2900,"NG")}.Concat(Enumerable.Range(1,12).Select(i=>Example("r"+i,810,"TR",i))).ToArray(),
    new[]{Example("uncertain",2300,"ES"),Example("u1",950,"TR",2)}
};
Check(examples.All(sample=>Dataset.Rules(sample.ToList(),sample[0]).Decision==Decision.Review),"all main few-shot examples are Review-eligible");
Dataset.Prepare();
var dev=Dataset.Load("development");
var held=Dataset.Load("heldout");
Check(!dev.Select(t=>t.Id).Intersect(held.Select(t=>t.Id)).Any() &&
    !dev.Select(t=>t.CardId).Intersect(held.Select(t=>t.CardId)).Any(),"disjoint cards and cases");
var historical=Dataset.Load("historical");
Check(Files.Fingerprint(historical)==Files.Fingerprint(DataGenerator.Generate()),"original seed reproduces dataset");
Check(EvalRunner.ReviewCases(historical).Select(t=>t.Id).ToHashSet().SetEquals(EvalRunner.Load(EvalRunner.MainPath).Select(r=>r.TransactionId)),"historical routing and labels");
var pilot=Plan.Create("pilot",library);
var confirm=Plan.Create("confirmation",library);
Check(pilot.Cases.Distinct().Count()==2 && Plan.Schedule(confirm).Distinct().Count()==112,"balanced schedule and repetitions");
Check(Plan.Schedule(confirm).Chunk(7).All(chunk=>chunk.Select(s=>s.Prompt).Distinct().Count()==7 && chunk.Select(s=>s.Id).Distinct().Count()==1),"matched case blocks");
string identity=Files.Fingerprint(pilot);
Check(new[]{pilot with {Model="other"},pilot with {DatasetHash="other"},pilot with {CodeHash="other"},
    pilot with {Temperature=1},pilot with {ToolRounds=1},pilot with {Tools=[]},pilot with {Conditions=[new("P2","1.0","other")]},
    pilot with {Cases=pilot.Cases.Reverse().ToArray()},pilot with {Design=pilot.Design with {Repetitions=5}}}
    .All(m=>Files.Fingerprint(m)!=identity),"condition and code invalidation");
Check(!Runner.ResultPath(confirm,new(confirm.Cases[0],"P2",1)).Equals(Runner.ResultPath(confirm,new(confirm.Cases[0],"P2",2))),"repetition isolation");

var t=new Transaction{Id="current",CardId="card",Amount=3501,Country="TR",Timestamp=new(2026,11,10)};
Transaction Peer(string id,DateTime time,string card="card")=>new(){Id=id,CardId=card,Timestamp=time,Country="TR",Amount=100};
var sample=new List<Transaction>{t,Peer("before",t.Timestamp.AddMinutes(-1)),Peer("later",t.Timestamp.AddMinutes(1)),Peer("tied",t.Timestamp),Peer("unrelated",t.Timestamp.AddDays(-2),"other")};
var tools=new FraudTools(sample,t);
var rule=Dataset.Rules(sample,t);
Check(tools.GetCardHistory().Single().Id=="before" && tools.GetCardStatistics().TransactionCount==1 && !rule.TriggeredRules.Contains("Burst"),"future, tie and foreign-card exclusion");
Check(new FraudTools([t],t).GetCardStatistics().TransactionCount==0,"missing history remains observable");
var input=JsonSerializer.Serialize(Dataset.Context(sample,t,rule),Files.Json);
Check(!new[]{"groundTruth","isAmbiguous","later","unrelated","tied"}.Any(input.Contains),"label and time leakage");
foreach(var invalid in new[]{"{}","[]","{\"verdict\":\"Reject\",\"reason\":1}","{\"verdict\":\"Reject\",\"reason\":\" \"}","{\"verdict\":\"Reject\",\"reason\":\"x\",\"debug\":1}","{\"verdict\":\"Reject\",\"verdict\":\"Approve\"}"})
    Check(Investigation.Parse(invalid) is {Failure:"invalid-schema",Verdict:null,JsonValid:true},"strict schema "+invalid);
Check(Investigation.Parse("prefix {}") is {Failure:"invalid-json",JsonValid:false,Verdict:null},"strict JSON");
Check(Investigation.Parse("{\"verdict\":\"Approve\",\"reason\":\"Evidence.\"}") is {SchemaValid:true,Verdict:"Approve"},"valid decision");
JsonObject Reply(object msg,string finish)=>JsonSerializer.SerializeToNode(new {choices=new[]{new {message=msg,finish_reason=finish}}})!.AsObject();
object Call(string tool,string args)=>new{role="assistant",tool_calls=new[]{new{id="x",type="function",function=new{name=tool,arguments=args}}}};
int turns=0;
var decision=await Investigation.Run(library["P3"],t,rule,tools,body=>
{
    var payload=JsonSerializer.SerializeToNode(body)!.AsObject();
    Check((string?)payload["messages"]![0]!["content"]==library["P3"].Text,"effective prompt on wire");
    Check(!payload.ToJsonString().Contains("groundTruth",StringComparison.OrdinalIgnoreCase),"label-free request");
    if(turns++==0) return Task.FromResult(Reply(Call("GetCardHistory","{\"maxItems\":1}"),"tool_calls"));
    Check(payload["messages"]!.AsArray().Last()!["content"]!.GetValue<string>().Contains("before"),"actual tool response sent");
    return Task.FromResult(Reply(new {content="{\"verdict\":\"Uncertain\",\"reason\":\"Only one prior purchase.\"}",reasoning_content="PRIVATE-FIXTURE"},"stop"));
});
Check(decision is {Finding.Verdict:"Uncertain",ToolCalls:1} && !JsonSerializer.Serialize(decision).Contains("PRIVATE-FIXTURE"),"safe final response and evidence");
var bad=await Investigation.Run(library["P2"],t,rule,tools,_=>Task.FromResult(Reply(Call("GetCountryRisk","{\"country\":null}"),"tool_calls")));
Check(bad is {Finding.Failure:"tool-error",Finding.Verdict:null},"tool failure distinct from abstention");
var limited=await Investigation.Run(library["P2"],t,rule,tools,_=>Task.FromResult(Reply(Call("GetCardStatistics","{}"),"tool_calls")));
Check(limited is {Finding.Failure:"tool-round-limit",ToolCalls:6},"bounded tool loop");
var blocked=await Investigation.Run(library["P2"],t,rule,tools,_=>throw new ProviderFailure("http-429"));
Check(blocked is {Finding.Failure:"http-429",Finding.JsonValid:null},"transport failure distinct from output failure");
var temp=Files.At("tests","obj","checks",Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temp);
try
{
    var counter=Path.Combine(temp,"usage.json");
    Check(DailyUsage.Charge(counter,2)==1 && DailyUsage.Charge(counter,2)==2,"pre-dispatch counting");
    Throws<DailyLimitReachedException>(()=>DailyUsage.Charge(counter,2),"provider budget hard stop");
    using(var gate=Files.Lock(counter+".lock")) Throws<IOException>(()=>DailyUsage.Charge(counter,3),"exclusive counter updates");
    File.WriteAllText(counter,"broken");
    Throws<JsonException>(()=>DailyUsage.Current(counter),"corrupt counter fails closed");
    var path=Path.Combine(temp,"result.json");
    var slot=Plan.Schedule(pilot).First();
    var condition=pilot.Conditions[0];
    Check(Runner.Existing(path,identity,slot,condition)==null,"missing checkpoint is runnable");
    var row=new Trial(identity,slot,condition,new {}, "Legit",false,decision,2,[new("finished",2,null,null)]);
    Files.Write(path,row,false);
    Check(Runner.Existing(path,identity,slot,condition)?.Outcome.Finding.Verdict=="Uncertain","durable result skip after restart");
    Throws<IOException>(()=>Files.Write(path,row,false),"duplicate prevention");
    Throws<InvalidDataException>(()=>Runner.Existing(path,"changed",slot,condition),"incompatible checkpoint refused");
    File.WriteAllText(path,"{");
    Throws<JsonException>(()=>Runner.Existing(path,identity,slot,condition),"corrupt checkpoint refused");
}
finally {Directory.Delete(temp,true);}
Console.WriteLine($"{passed} offline C# checks passed.");
