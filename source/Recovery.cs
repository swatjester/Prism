using System.Text.Json;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Text;
internal static partial class Palette
{
    internal static string Digest(string text)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    internal sealed partial class Session
    {
        // The legacy plugin left no durable owner ID. Never acquire a rule by class alone.
        internal sealed record Review(object Engine,object Classes,object Snapshot,
            Dictionary<object,string> Candidates,string Config,string Code,long Expires);
        Review? pending;
        const string Retry="Recovery expired or changed. Run /prism recover again.";
        static bool Matches(object r,Paint p)=>
            Class(r)==Tag && (string)Get(r,"Pattern")==p.Pattern &&
            (string)Get(r,"ForegroundColor")==p.Color && (string)Get(r,"BackgroundColor")==p.Background &&
            Get(r,"Scope").ToString()=="Character" && Get(r,"MatchType").ToString()=="Regex" &&
            !(bool)Get(r,"CaseSensitive") && (bool)Get(r,"IsEnabled") &&
            (string)Get(r,"SoundFile")=="" && (string)Get(r,"Speak")=="" &&
            Items(r,"Windows").Cast<string>().Order().SequenceEqual(p.Windows.Order());
        static bool Exact(object[] block,List<Paint> expected)=>block.Length==expected.Count &&
            expected.Select((p,i)=>Matches(block[i],p)).All(x=>x);

        // A newer save can add items or change the quality. Require every old
        // item (including all of its brief highlights) in order at one quality.
        static bool CompleteItems(object[] block,string json){
            var root=JsonNode.Parse(json) as JsonObject;
            if(root?["Rules"] is not JsonArray rows)return false;
            foreach(int q in new[]{0,8,16,32}){
                int at=0;
                bool gradient=false;
                foreach(var row in rows){
                    var one=new JsonObject{["Version"]=8,["Quality"]=q,["ApplyLimit"]=4096,
                        ["Rules"]=new JsonArray(row!.DeepClone())};
                    var group=Generate(one.ToJsonString());
                    if(!Matches(block[at],group[0]))continue;
                    if(group.Count>block.Length-at||group.Where((p,i)=>!Matches(block[at+i],p)).Any())break;
                    gradient|=group.Select(p=>p.Color).Distinct().Skip(1).Any();
                    at+=group.Count;
                    if(at==block.Length){if(gradient)return true;break;}
                }
            }
            return false;
        }
        internal static string? EditorSnapshot(string path){
            if(!File.Exists(path))return null;
            // Read only the embedded configuration, never execute the page or parse its catalog.
            using var reader=File.OpenText(path);
            const string prefix="const old=decode('";
            for(int n=0;n<256&&reader.ReadLine() is string line;n++){
                if(!line.StartsWith(prefix,StringComparison.Ordinal))continue;
                int end=line.IndexOf("'),pal=",StringComparison.Ordinal);
                if(end<=prefix.Length)return null;
                return Encoding.UTF8.GetString(Convert.FromBase64String(line[prefix.Length..end]));
            }
            return null;
        }
        void GuardClass(object c){
            if(!Names(c).Contains(Tag)||!Active(c,Tag)||Scope(c,Tag)!="Character"||
               References(core).Any(k=>k.Key!="Highlights"&&k.Value.Any(s=>Same(s,Tag))))
                throw new InvalidOperationException("Recovery blocked. Prism class missing, inactive, shared or changed.");
        }
        internal string Preview(object h,string json,List<Paint> paints,Func<string?> prior){
            pending=null;
            var c=Get(h,"Classes");
            if(busy||!ReferenceEquals(h,Get(core,"Highlights"))||!ReferenceEquals(c,Get(core,"Classes")))throw Unsupported();
            GuardClass(c);
            var snapshot=Get(h,"RuleSnapshot");
            var all=Items(h,"RuleSnapshot");
            var block=all.Where(r=>Same(Class(r),Tag)).ToArray();
            if(block.Length==0||block.Any(Mine)||block.Length>4096||
               !all.SkipWhile(r=>!Same(Class(r),Tag)).Take(block.Length).SequenceEqual(block,ReferenceEqualityComparer.Instance))
                throw new InvalidOperationException("No single unowned Prism block. Nothing changed. Use /prism baseline.");
            string evidence;
            if(Exact(block,paints))evidence="exact saved configuration";
            else if(CompleteItems(block,json))evidence="complete saved item groups";
            else if(prior() is string old&&Exact(block,Generate(old)))evidence="exact previous configuration";
            else throw new InvalidOperationException("Cannot verify all legacy rules. No changes. See README for recovery with a previous configuration.");
            var plan=new Review(h,c,snapshot,Prepare(block),Digest(json),Guid.NewGuid().ToString("N")[..10],Environment.TickCount64+300000);
            Validate(all,paints,plan);
            pending=plan;
            return $"Preview only: {block.Length} {Tag} rules ({evidence}) → {paints.Count} saved rules. Preserve {all.Length-block.Length} others. Only if all {block.Length} belong to Prism, run /prism recover {plan.Code} within 5 minutes.";
        }
        internal string Confirm(object h,string json,List<Paint> paints,string code,Action repaint){
            var plan=pending;
            pending=null;
            if(plan==null||plan.Code!=code||plan.Config!=Digest(json)||!ReferenceEquals(plan.Engine,h))
                throw new InvalidOperationException(Retry);
            return Change(h,paints,repaint,plan);
        }
        internal void Validate(object[] live,List<Paint> paints,Review? plan){
            if(paints.Count==0)return;
            var h=Get(core,"Highlights");
            var c=Get(core,"Classes");
            if(!ReferenceEquals(Get(h,"Classes"),c))throw Unsupported();
            if(plan!=null){
                if(Environment.TickCount64>plan.Expires||!ReferenceEquals(h,plan.Engine)||!ReferenceEquals(c,plan.Classes)||
                   !ReferenceEquals(Get(h,"RuleSnapshot"),plan.Snapshot)||
                   live.Count(plan.Candidates.ContainsKey)!=plan.Candidates.Count||
                   plan.Candidates.Any(k=>Stamp(k.Key)!=k.Value))throw new InvalidOperationException(Retry);
                GuardClass(c);
            }
            if(Has(c)&&!Active(c,Tag))throw new InvalidOperationException("Existing Prism class inactive. Left unchanged.");
            var patterns=paints.Select(p=>p.Pattern).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if(plan!=null)patterns.UnionWith(plan.Candidates.Keys.Select(r=>(string)Get(r,"Pattern")));
            bool sameContext=Current();
            foreach(var r in live){
                if(plan?.Candidates.ContainsKey(r)==true||sameContext&&Mine(r))continue;
                if(Same(Class(r),Tag))throw new InvalidOperationException("Unowned PrismEquip01 highlights. No changes. Run /prism baseline and /prism recover before reopening the editor.");
                if(patterns.Contains((string)Get(r,"Pattern")))throw new InvalidOperationException("Highlight conflict: "+Get(r,"Pattern")+". Existing highlight preserved.");
            }
        }
        internal void Check(List<Paint> paints){Validate(Items(Get(core,"Highlights"),"RuleSnapshot"),paints,null);StageDisplay(paints);}
        internal bool CanUnload=>!busy&&owned.Count>0&&Current();
    }
}
