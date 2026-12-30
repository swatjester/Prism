using System.Collections;
using System.Reflection;

internal static partial class Palette
{
    static object Get(object o,string key) => o.GetType().GetProperty(key)?.GetValue(o)
        ?? throw new NotSupportedException("Unavailable Genie property "+key);
    static object[] Items(object o,string key)=>((IEnumerable)Get(o,key)).Cast<object>().ToArray();
    static string Class(object r)=>(string)Get(r,"ClassName");
    static bool Same(string a,string b)=>StringComparer.OrdinalIgnoreCase.Equals(a,b);
    static string Scope(object c,string name)=>c.GetType().GetMethod("ScopeOf")!.Invoke(c,[name])!.ToString()!;
    static bool Active(object c,string name)=>(bool)c.GetType().GetMethod("IsActive")!.Invoke(c,[name])!;
    static string[] Names(object c)=>Items(c,"Names").Cast<string>().ToArray();
    static bool Has(object c)=>Names(c).Any(n=>Same(n,Tag));
    static readonly (string Engine,string Collection)[] Sources=[
        ("Highlights","RuleSnapshot"),("Triggers","Triggers"),("Aliases","Aliases"),
        ("Macros","Rules"),("Gags","Rules"),("Substitutes","Rules"),("Shunts","Rules")];

    // Disabled entries still count as dependencies. Never read command bodies.
    static Dictionary<string,string[]> References(object core){
        var map=new Dictionary<string,string[]>();
        foreach(var (engine,collection) in Sources)
            map.Add(engine,Items(Get(core,engine),collection).Select(Class).ToArray());
        return map;
    }

    internal sealed partial class Session : IDisposable
    {
        readonly object core;
        object? classes,engine;
        EventInfo? changed;
        bool claim,creating,busy;
        int creationEvents;
        Dictionary<object,string> owned=new(ReferenceEqualityComparer.Instance);
        internal Session(object core)=>this.core=core;
        static string Stamp(object r)=>System.Text.Json.JsonSerializer.Serialize(new object[]{
            Get(r,"ClassName"),Get(r,"Pattern"),Get(r,"ForegroundColor"),Get(r,"BackgroundColor"),
            Get(r,"MatchType"),Get(r,"CaseSensitive"),Get(r,"IsEnabled"),Get(r,"Scope"),
            Get(r,"SoundFile"),Get(r,"Speak"),Items(r,"Windows").Cast<string>().Order().ToArray()});
        internal HashSet<object> People=new(ReferenceEqualityComparer.Instance);
        internal void ReportNames(List<Paint> paints,Action<string> echo){
            var matches=paints.Select(p=>p.Social).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
            if(matches.Count==0)return;
            try{
                var count=Items(Get(core,"NameHighlights"),"Rules").Count(r=>matches.Contains((string)Get(r,"Name")));
                if(count!=0)echo($"[Prism] {count} matching Genie Names entries may override People colors. Existing Names left intact.");
            }catch(NotSupportedException){echo("[Prism] Could not check Genie Names priority.");}
        }
        internal bool Mine(object r)=>owned.TryGetValue(r,out var stamp)&&stamp==Stamp(r);
        internal string[] Baseline(){
            var h=Get(core,"Highlights");
            var c=Get(core,"Classes");
            if(!ReferenceEquals(Get(h,"Classes"),c))throw Unsupported();
            var rules=Items(h,"RuleSnapshot");
            var refs=References(core);
            var names=Names(c);
            var master=(bool)Get(h,"Enabled");
            int eligible=rules.Count(r=>(bool)Get(r,"IsEnabled")&&Active(c,Class(r)));
            var lines=new List<string>{
                $"Runtime only | strings {rules.Length}, eligible {(master?eligible:0)}, master {master}, names {Items(Get(core,"NameHighlights"),"Rules").Length}, presets {Items(Get(core,"Presets"),"Presets").Length}",
                $"Session rules {rules.Count(Mine)}, {Tag} present {Has(c)}, combat display {display?.Status??"off"}, cleanup claim {claim&&ReferenceEquals(classes,c)&&ReferenceEquals(engine,h)}, classes {names.Length}"};
            foreach(var name in names.Order(StringComparer.OrdinalIgnoreCase)){
                var counts=refs.Select(p=>(p.Key,N:p.Value.Count(x=>Same(x,name)))).Where(p=>p.N>0);
                var summary=string.Join(", ",counts.Select(p=>$"{p.Key} {p.N}"));
                lines.Add($"{name} | {Scope(c,name)} | {(Active(c,name)?"active":"inactive")} | explicit memberships incl. disabled: {(summary.Length==0?"none":summary)}");
            }
            return lines.ToArray();
        }
        void OnChanged(){
            // Any later class mutation makes uninterrupted ownership uncertain.
            if(creating && ++creationEvents==1)return;
            claim=false;
        }
        void StopWatching(){
            claim=false;
            changed?.RemoveEventHandler(classes,(Action)OnChanged);
            changed=null;
        }
        public void Dispose(){pending=null;SwitchDisplay(null);StopWatching();owned.Clear();People.Clear();engine=classes=null;}
        internal void Create(){
            var c=classes!;
            if(Has(c)||References(core).Values.Any(a=>a.Any(n=>Same(n,Tag))))
                throw new InvalidOperationException("Class or dependent rule appeared. Refusing creation.");
            var ev=c.GetType().GetEvent("Changed")??throw Unsupported();
            if(ev.EventHandlerType!=typeof(Action))throw Unsupported();
            ev.AddEventHandler(c,(Action)OnChanged);
            changed=ev;
            creationEvents=0;
            creating=true;
            try{c.GetType().GetMethod("Ensure")!.Invoke(c,[Tag,true]);}
            finally{creating=false;claim=creationEvents==1;}
            if(!claim||!Has(c)||!Active(c,Tag)||Scope(c,Tag)!="Character")
                throw new InvalidOperationException("Cannot verify Prism class creation.");
        }
        internal void Published(Dictionary<object,string> next)=>owned=next;
        internal static Dictionary<object,string> Prepare(IEnumerable<object> rules)
            =>rules.ToDictionary(x=>x,Stamp,ReferenceEqualityComparer.Instance);
        internal bool Current()=>ReferenceEquals(Get(core,"Highlights"),engine)&&
            ReferenceEquals(Get(core,"Classes"),classes)&&ReferenceEquals(Get(engine!,"Classes"),classes);
        string Cleanup(){
            var c=classes!;
            try{
                if(!claim||!Current()||!Has(c)||!Active(c,Tag)||Scope(c,Tag)!="Character")
                    return "No class removed (ownership absent or uncertain).";
                var hits=References(core).Where(p=>p.Value.Any(x=>Same(x,Tag))).Select(p=>p.Key).ToArray();
                if(hits.Length>0)return "Class retained for "+string.Join(", ",hits);
                if(!claim||!Current())return "Class retained (context changed).";
                StopWatching();
                var removed=(bool)c.GetType().GetMethod("Remove",[typeof(string)])!.Invoke(c,[Tag])!;
                return removed&&!Has(c)?"Session class removed.":"Verify class state manually.";
            }catch(Exception ex){return "Cleanup incomplete. Verify class state. "+ex.GetBaseException().Message;}
            finally{StopWatching();}
        }
        internal string Change(object h,List<Paint> paints,Action repaint,Review? review=null){
            pending=null;
            if(busy)throw new InvalidOperationException("Prism change already in progress.");
            busy=true;
            try{
                var c=Get(h,"Classes");
                if(!ReferenceEquals(Get(core,"Highlights"),h)||!ReferenceEquals(Get(core,"Classes"),c))
                    throw Unsupported();
                if(!ReferenceEquals(engine,h)||!ReferenceEquals(classes,c)){
                    Dispose();engine=h;classes=c;
                }
                var live=Items(h,"RuleSnapshot");
                if(paints.Count==0&&display==null&&!live.Any(Mine)){
                    owned.Clear();People.Clear();
                    return "No session rules to clear. "+Cleanup();
                }
                if(paints.Count>0&&Has(c)&&!Active(c,Tag))
                    throw new InvalidOperationException("Existing Prism class inactive. Left unchanged.");
                bool newClass=paints.Count>0&&!Has(c);
                if(newClass)StopWatching();
                try{Replace(h,paints,repaint,this,review);}
                catch(Exception e){
                    var note=newClass?Cleanup():"";
                    throw new InvalidOperationException(e.GetBaseException().Message+" "+note);
                }
                return paints.Count==0?Cleanup():"Session highlights applied.";
            }finally{busy=false;}
        }
    }
}
