using System.Collections;
using System.Collections.Specialized;
using System.Reflection;
using System.Text.RegularExpressions;

internal static partial class Palette
{
    internal sealed partial class Session
    {
        volatile Display? display;
        void SwitchDisplay(Display? next){
            var previous=Interlocked.Exchange(ref display,next);
            previous?.Stop();
            next?.Start();
        }
        internal Action StageDisplay(List<Paint> paints){
            var choices=paints.Where(p=>p.Rank>=0&&p.Shade==0).ToArray();
            var next=choices.Length==0?null:new Display(this,choices);
            return ()=>SwitchDisplay(next);
        }

        // The public text hook precedes scripts. Only observe UI additions, and
        // defer Replace until ObservableCollection has finished notifying listeners.
        sealed class Display
        {
            readonly Session owner;
            readonly Paint settings;
            readonly bool blood,stun;
            readonly Action<Action> post;
            readonly (Regex Rx,string Label,int Rank)[] rules;
            readonly List<INotifyCollectionChanged> sources=new();
            readonly object gate=new();
            object? vm;
            int gameHits,combatHits;
            volatile string state="pending";
            public string Status=>$"{state} (Game {gameHits}, Combat {combatHits})";
            static Type Loaded(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).FirstOrDefault(t=>t!=null)
                ??throw new NotSupportedException("Missing display API "+name);
            public Display(Session session,Paint[] paints){
                owner=session;
                settings=paints[0];
                blood=paints.Any(p=>p.Rank==BloodKey);stun=paints.Any(p=>p.Rank==StunKey);
                rules=paints.Where(p=>p.Rank<BloodKey).Select(p=>(new Regex(p.Pattern,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(50)),p.Number?$" ({p.Rank}/23)":"",p.Rank)).ToArray();
                var type=Loaded("Avalonia.Threading.Dispatcher");
                var ui=type.GetProperty("UIThread")!.GetValue(null)!;
                var method=type.GetMethods().Single(m=>m.Name=="Post"&&m.GetParameters() is [var a,var b]&&a.ParameterType==typeof(Action)&&b.ParameterType.Name=="DispatcherPriority");
                post=callback=>method.Invoke(ui,[callback,Activator.CreateInstance(method.GetParameters()[1].ParameterType)]);
                Loaded("Avalonia.Application");
            }
            public void Start(){
                try{post(Attach);}catch(Exception ex){Fail(ex);}
            }
            public void Stop(){
                lock(gate){
                    foreach(var s in sources)s.CollectionChanged-=Added;
                    sources.Clear();
                }
            }
            void Fail(Exception e){
                Stop();
                state="inactive · "+e.GetBaseException().Message;
                try{if(owner.display==this)((Genie.Plugins.IPluginHost)owner.core).Echo("[Prism] Combat display "+state);}catch{}
            }
            void Attach(){
                try{
                    lock(gate){
                        if(owner.display!=this)return;
                        var app=Loaded("Avalonia.Application").GetProperty("Current")!.GetValue(null)!;
                        vm=Get(Get(Get(app,"ApplicationLifetime"),"MainWindow"),"DataContext");
                        if(!ReferenceEquals(Get(vm,"Core"),owner.core))throw Unsupported();
                        foreach(var pane in new[]{Get(vm,"GameText"),Get(Get(vm,"StreamTabs"),"Combat")}){
                            var lines=(IList)Get(pane,"Lines");
                            var row=lines.GetType().GetGenericArguments().Single();
                            if(lines.IsReadOnly||row.GetMethod("<Clone>$")==null||new[]{"Text","BoldSpans","Links","PresetSpans"}.Any(n=>row.GetProperty(n)?.CanWrite!=true))throw Unsupported();
                            var s=(INotifyCollectionChanged)lines;
                            sources.Add(s);s.CollectionChanged+=Added;
                        }
                        state="ready";
                    }
                }catch(Exception e){Fail(e);}
            }
            static readonly string[] endings=[" hit"," strike"," blow"];
            void Added(object? sender,NotifyCollectionChangedEventArgs e){
                if(e.Action!=NotifyCollectionChangedAction.Add||owner.display!=this||sender is not IList list)return;
                try{
                    foreach(var row in e.NewItems!){
                        var text=(string)Get(row,"Text");
                        if(text.Length>16384||!endings.Any(w=>text.Contains(w,StringComparison.OrdinalIgnoreCase))||
                            (bool)Get(row,"IsEcho"))continue;
                        post(()=>Render(list,row,text,e.NewStartingIndex));
                    }
                }catch(Exception ex){Fail(ex);}
            }
            void Render(IList list,object row,string text,int index){
                try{
                    if(owner.display!=this||state!="ready"||!owner.Current()||!ReferenceEquals(Get(vm!,"Core"),owner.core))return;
                    if(!(bool)Get(owner.engine!,"Enabled")||!Active(owner.classes!,Tag))return;
                    while(index>=0&&(index>=list.Count||!ReferenceEquals(list[index],row)))index--;
                    if(index<0)return;
                    var hits=new List<(int Start,int End,string Label,int Rank)>();
                    foreach(var (rx,label,rank) in rules)
                        foreach(Match m in rx.Matches(text)){
                            var g=m.Groups[1];
                            hits.Add((g.Index,g.Index+g.Length,g.Value.Contains('/')?"":label,rank));
                        }
                    if(hits.Count==0)return;
                    hits.Sort((a,b)=>a.Start.CompareTo(b.Start));
                    var areas=new List<(int Start,int End,int Rank)>();
                    var bold=row.GetType().GetProperty("BoldSpans")!.GetValue(row) as IEnumerable;
                    foreach(var hit in hits){
                        int left=hit.Start,right=hit.End;
                        if(bold!=null)foreach(var span in bold){
                            int a=(int)Get(span,"Start"),b=checked(a+(int)Get(span,"Length"));
                            if(a<=hit.Start&&b>=hit.End&&a>=0&&b<=text.Length&&
                               hits.Count(h=>h.Start>=a&&h.End<=b)==1){
                                left=a;right=b;break;
                            }
                        }
                        int end=right>hit.End?right:text.Length;
                        int next=hits.FindIndex(h=>h.Start>hit.Start);
                        if(next>=0)end=Math.Min(end,hits[next].Start);
                        int depth=0;
                        var effects=new List<(int Start,int End,int Rank)>();
                        if(blood||stun||settings.Area=="Location"){
                            int begin=hit.End;
                            for(int j=begin;j<end;j++){
                                char ch=text[j];
                                if(ch=='('){
                                    if(depth++==0)Scan(begin,j);
                                }else if(ch==')'&&depth>0){
                                    if(--depth==0)begin=j+1;
                                }else if(depth==0&&ch is '.' or '!' or '?' or '\n' or '\r'){end=j;break;}
                            }
                            if(depth==0)Scan(begin,end);
                        }
                        void Scan(int from,int to){
                            if((!blood&&!stun)||to<=from)return;
                            var tail=text[from..to];
                            foreach(Match m in effectPattern.Matches(tail)){
                                bool isBlood=m.Groups["blood"].Success;
                                if(!(isBlood?blood:stun)||negative.IsMatch(tail[Math.Max(0,m.Index-80)..m.Index]))continue;
                                if(ended.IsMatch(tail[(m.Index+m.Length)..]))continue;
                                int level=m.Groups["light"].Success?1:m.Groups["medium"].Success?2:m.Groups["heavy"].Success?3:0;
                                effects.Add((from+m.Index,from+m.Index+m.Length,(isBlood?BloodKey:StunKey)+level));
                            }
                        }
                        areas.AddRange(effects);
                        if(settings.Area=="Result"){
                            foreach(var effect in effects){
                                if(left<effect.Start)areas.Add((left,effect.Start,hit.Rank));
                                left=effect.End;
                            }
                            if(left<right)areas.Add((left,right,hit.Rank));
                            continue;
                        }
                        areas.Add((hit.Start,hit.End,hit.Rank));
                        if(settings.Area!="Location")continue;
                        foreach(Match part in anatomy.Matches(text,hit.End)){
                            if(part.Index>=end)break;
                            if(text.LastIndexOf('(',part.Index)>text.LastIndexOf(')',part.Index))continue;
                            areas.Add((part.Index,part.Index+part.Length,hit.Rank));
                        }
                    }
                    areas.Sort((a,b)=>a.Start.CompareTo(b.Start));
                    string result=new string(text.AsSpan());
                    foreach(var h in hits.AsEnumerable().Reverse())result=result.Insert(h.End,h.Label);
                    int Shift(int pos)=>hits.Where(h=>h.End<=pos).Sum(h=>h.Label.Length);
                    var ranges=new List<InkRange>();
                    foreach(var area in areas){
                        int first=area.Start+Shift(area.Start),last=area.End+Shift(area.End);
                        if(!settings.Gradient){ranges.Add(new(first,last,area.Rank,0));continue;}
                        int n=0;
                        for(int j=first;j<last;){
                            int len=System.Globalization.StringInfo.GetNextTextElementLength(result.AsSpan(j,last-j));
                            ranges.Add(new(j,j+len,area.Rank,6-Math.Abs(6-n++%12)));
                            j+=len;
                        }
                    }
                    var copy=Clone(row);
                    Set(copy,"Text",result);
                    foreach(var key in new[]{"BoldSpans","Links","PresetSpans"}){
                        var prop=row.GetType().GetProperty(key)!;
                        if(prop.GetValue(row) is not IEnumerable spans)continue;
                        var parts=new List<object>();
                        foreach(var span in spans){
                            int start=(int)Get(span,"Start"),end=checked(start+(int)Get(span,"Length"));
                            if(start<0||end>text.Length||end<start)return;
                            void Emit(int left,int right){
                                if(left>=right)return;

                                var part=Clone(span);
                                Set(part,"Start",left+Shift(left));
                                Set(part,"Length",right-left+hits.Where(h=>h.End>left&&h.End<right).Sum(h=>h.Label.Length));
                                parts.Add(part);
                            }
                            foreach(var h in areas){
                                if(h.Start>=end||h.End<=start)continue;
                                if(key=="Links")return; // Never modify a clickable damage phrase.
                                if(key!="BoldSpans")continue;
                                Emit(start,h.Start);start=Math.Max(start,h.End);
                            }
                            Emit(start,end);
                        }
                        var values=Array.CreateInstance(prop.PropertyType.GetGenericArguments().Single(),parts.Count);
                        for(int i=0;i<parts.Count;i++)values.SetValue(parts[i],i);
                        prop.SetValue(copy,values);
                    }
                    if(owner.display!=this||!ReferenceEquals(list[index],row))return;
                    ink.Add(result,ranges);
                    list[index]=copy;
                    if(Same((string)Get(row,"Window"),"Combat"))combatHits+=hits.Count;else gameHits+=hits.Count;
                }catch(Exception ex){Fail(ex);}
            }
            static object Clone(object item)=>item.GetType().GetMethod("<Clone>$")!.Invoke(item,null)!;
            static void Set(object item,string key,object value)=>item.GetType().GetProperty(key)!.SetValue(item,value);
        }
    }
}

internal static partial class Palette
{
    // Genie enumerates one set of match positions per foreground. Share the
    // resolved positions across those queries, scoped to this exact display
    // string so equal chat/script text cannot pick up combat formatting.
    sealed record InkRange(int Start,int End,int Rank,int Shade);
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<string,List<InkRange>> ink=new();
    sealed class CombatInk:Regex
    {
        public CombatInk(Paint paint):base("(?!)"){
            factory=new InkFactory(paint.Rank,paint.Shade,paint.Gradient);
        }
        sealed class InkFactory(int rank,int shade,bool gradient):RegexRunnerFactory
        {
            protected override RegexRunner CreateInstance()=>new Reader(rank,shade,gradient);
        }
        sealed class Reader(int rank,int shade,bool gradient):RegexRunner
        {
            protected override void Scan(ReadOnlySpan<char> input){
                if(runtext!=null&&ink.TryGetValue(runtext,out var ranges))
                    foreach(var r in ranges){
                        if(r.Start<runtextpos||r.Rank!=rank||(gradient&&r.Shade!=shade))continue;
                        Capture(0,r.Start,r.End);
                        runtextpos=r.End;
                        return;
                    }
                runtextpos=input.Length;
            }
        }
    }
    // Only explicit consequences in the recognized hit clause. No hit-rank inference.
    const string Grade=@"(?:(?<light>lightly|slightly|briefly|mildly|momentarily|light|slight|minor|small|mild|brief)|(?<medium>moderately|solidly|moderate)|(?<heavy>heavily|badly|severely|profoundly|massively|completely|deeply|profusely|copiously|violently|heavy|severe|massive|profuse|major|deep|serious|seriously))";
    static readonly Regex effectPattern=new(
        @"\b(?:"+Grade+@" +)?(?:(?<blood>bleeders?|bleeding(?: +(?:wounds?|cuts?))?|bleed(?:s)?|blood +(?:gushes|spurts|pours|streams))|stunn(?:ing|ed)|stuns?)(?: +(?:it|him|her|them|you))?(?: +"+Grade+@")?\b",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(40));
    static readonly Regex ended=new(@"^ +(?:stops?|stopped|ends?|ended|ceases?|has stopped|is gone|wears off|wore off)\b",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(40));
    static readonly Regex negative=new(@"\b(?:no|not|never|without|isn't|isn’t|fails? to|avoids?|prevents?|stops?|already|nearly|almost|barely misses|previously|unable to|immune to|resists?)(?: +\w+){0,3} +$",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(40));
    static readonly Regex anatomy=new(
        @"\b(?:(?:left|right|upper|lower|front|rear|hind|both|back of the)\s+){0,3}(?:heads?|faces?|foreheads?|skulls?|temples?|eyes?|ears?|noses?|mouths?|jaws?|chins?|necks?|throats?|shoulders?|arms?|forearms?|elbows?|wrists?|hands?|fingers?|thumbs?|chests?|ribs?|backs?|spines?|abdomens?|bell(?:y|ies)|stomachs?|sides?|flanks?|hips?|waists?|groins?|legs?|thighs?|hamstrings?|knees?|shins?|calf|calves|ankles?|foot|feet|toes?|tails?|wings?|paws?|claws?|snouts?|muzzles?|tentacles?)\b",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(50));
}
