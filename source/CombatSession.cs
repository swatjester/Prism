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
            var badges=paints.Select(p=>p.Badge).OfType<Person>().ToArray();
            var next=choices.Length==0&&badges.Length==0?null:new Display(this,choices,badges);
            return ()=>SwitchDisplay(next);
        }

        // The public text hook precedes scripts. Only observe UI additions, and
        // defer Replace until ObservableCollection has finished notifying listeners.
        sealed class Display
        {
            readonly Session owner;
            readonly Paint? settings;
            readonly Dictionary<string,Person> badges;
            readonly Regex? names;
            int decorated;
            readonly Action<Action> post;
            readonly (Regex Rx,string Label,int Rank)[] rules;
            readonly List<INotifyCollectionChanged> sources=new();
            readonly object gate=new();
            object? vm;
            int gameHits,combatHits;
            volatile string state="pending";
            public string Status=>$"{state} (Game {gameHits}, Combat {combatHits}, decorated {decorated})";
            static Type Loaded(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).FirstOrDefault(t=>t!=null)
                ??throw new NotSupportedException("Missing display API "+name);
            public Display(Session session,Paint[] paints,Person[] people){
                owner=session;
                settings=paints.FirstOrDefault();
                badges=people.ToDictionary(p=>p.Text,StringComparer.OrdinalIgnoreCase);
                if(people.Length>0)names=new Regex(@"\b(?:"+string.Join("|",badges.Keys.OrderByDescending(s=>s.Length).Select(Regex.Escape))+@")\b",
                    RegexOptions.CultureInvariant|RegexOptions.IgnoreCase,TimeSpan.FromMilliseconds(50));
                rules=paints.Select(p=>(new Regex(p.Pattern,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(50)),p.Number?$" ({p.Rank}/23)":"",p.Rank)).ToArray();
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
                        var tabs=Get(vm,"StreamTabs");
                        var panes=new List<object>{Get(vm,"GameText"),Get(tabs,"Combat")};
                        if(badges.Values.Any(p=>p.Windows.Contains("thoughts")))panes.Add(Get(tabs,"Thoughts"));
                        foreach(var pane in panes){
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
                        if(text.Length>16384||(bool)Get(row,"IsEcho")||row.GetType().GetProperty("Image")?.GetValue(row)!=null)continue;
                        bool damage=settings!=null&&!Same((string)Get(row,"Window"),"Thoughts")&&endings.Any(w=>text.Contains(w,StringComparison.OrdinalIgnoreCase));
                        if(!damage&&!HasName(text))continue;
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
                    if(!Same((string)Get(row,"Window"),"Thoughts"))foreach(var (rx,label,rank) in rules)
                        foreach(Match m in rx.Matches(text)){
                            var g=m.Groups[1];
                            hits.Add((g.Index,g.Index+g.Length,g.Value.Contains('/')?"":label,rank));
                        }
                    if(hits.Count==0){
                        var changed=Decorate(row,text,new());
                        if(changed!=row&&owner.display==this&&ReferenceEquals(list[index],row))list[index]=changed;
                        return;
                    }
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
                        if(settings!.Area=="Result"){
                            areas.Add((left,right,hit.Rank));continue;
                        }
                        areas.Add((hit.Start,hit.End,hit.Rank));
                        if(settings!.Area!="Location")continue;
                        int end=right>hit.End?right:text.Length;
                        int next=hits.FindIndex(h=>h.Start>hit.Start);
                        if(next>=0)end=Math.Min(end,hits[next].Start);
                        int depth=0;
                        for(int j=hit.End;j<end;j++){
                            char ch=text[j];
                            if(ch=='(')depth++;
                            if(ch==')'&&depth>0)depth--;
                            if(depth==0&&ch is '.' or '!' or '?' or '\n'){end=j;break;}
                        }
                        foreach(Match part in anatomy.Matches(text,hit.End)){
                            if(part.Index>=end)break;
                            if(text.LastIndexOf('(',part.Index)>text.LastIndexOf(')',part.Index))continue;
                            areas.Add((part.Index,part.Index+part.Length,hit.Rank));
                        }
                    }
                    string result=new string(text.AsSpan());
                    foreach(var h in hits.AsEnumerable().Reverse())result=result.Insert(h.End,h.Label);
                    int Shift(int pos)=>hits.Where(h=>h.End<=pos).Sum(h=>h.Label.Length);
                    var ranges=new List<InkRange>();
                    foreach(var area in areas){
                        int first=area.Start+Shift(area.Start),last=area.End+Shift(area.End);
                        if(!settings!.Gradient){ranges.Add(new(first,last,area.Rank,0));continue;}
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
                    list[index]=Decorate(copy,result,ranges);
                    if(Same((string)Get(row,"Window"),"Combat"))combatHits+=hits.Count;else gameHits+=hits.Count;
                }catch(Exception ex){Fail(ex);}
            }
            static readonly HashSet<string> staffTitles=new(StringComparer.OrdinalIgnoreCase){"GameMaster","Game Master","GameHost","Game Host"};
            static readonly Regex staffName=new(@"\G +\p{Lu}[\p{L}’'-]{1,39}\b",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(50));
            bool HasName(string text){
                try{return names?.IsMatch(text)==true;}catch(RegexMatchTimeoutException){return false;}
            }
            object Decorate(object row,string text,List<InkRange> ranges){
                if(names==null)return row;
                var edits=new List<(int a,int b,string left,string right)>();
                var window=(string)Get(row,"Window");
                try{
                    foreach(Match m in names.Matches(text)){
                        if(edits.Count>0&&edits[^1].b>m.Index)continue;
                        if(!badges.TryGetValue(m.Value,out var p)||!p.Windows.Any(w=>Same(w,window)))continue;
                        int a=m.Index,b=a+m.Length;
                        // Bracket a title and a following capitalized name together.
                        if(staffTitles.Contains(p.Text)){
                            var next=staffName.Match(text,b);
                            if(next.Success)b+=next.Length;
                        }
                        if(ranges.Any(r=>r.Start<b&&r.End>a))continue;
                        var left=p.Prefix==""?"":p.Prefix+" ";
                        var right=p.Suffix==""?"":" "+p.Suffix;
                        if(text.AsSpan(0,a).EndsWith(left)&&text.AsSpan(b).StartsWith(right))continue;
                        edits.Add((a,b,left,right));
                        if(edits.Count>64)return row;
                    }
                }catch(RegexMatchTimeoutException){return row;}
                if(edits.Count==0)return row;
                // UTF-16 offsets are what Genie uses for hyperlinks and formatting.
                int Offset(int pos,bool start)=>pos+edits.Sum(e=>
                    (e.a<pos||start&&e.a==pos?e.left.Length:0)+(e.b<pos||start&&e.b==pos?e.right.Length:0));
                var copy=Clone(row);
                foreach(string key in new[]{"Links","PresetSpans","BoldSpans"}){
                    var prop=row.GetType().GetProperty(key)!;
                    if(prop.GetValue(row) is not IEnumerable spans)continue;
                    var parts=new List<object>();
                    foreach(var span in spans){
                        int a=(int)Get(span,"Start"),b=a+(int)Get(span,"Length");
                        if(a<0||b<a||b>text.Length)return row;
                        if(key=="Links"&&edits.Any(e=>e.a>a&&e.a<b||e.b>a&&e.b<b))return row;
                        var item=Clone(span);
                        Set(item,"Start",Offset(a,true));
                        Set(item,"Length",Math.Max(0,Offset(b,false)-Offset(a,true)));
                        parts.Add(item);
                    }
                    var array=Array.CreateInstance(prop.PropertyType.GetGenericArguments().Single(),parts.Count);
                    for(int i=0;i<parts.Count;i++)array.SetValue(parts[i],i);
                    prop.SetValue(copy,array);
                }
                string result=text;
                foreach(var e in edits.AsEnumerable().Reverse())result=result.Insert(e.b,e.right).Insert(e.a,e.left);
                Set(copy,"Text",result);
                if(ranges.Count>0)ink.Add(result,ranges.Select(r=>r with{Start=Offset(r.Start,true),End=Offset(r.End,false)}).ToList());
                decorated+=edits.Count;
                return copy;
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
    static readonly Regex anatomy=new(
        @"\b(?:(?:left|right|upper|lower|front|rear|hind|both|back of the)\s+){0,3}(?:heads?|faces?|foreheads?|skulls?|temples?|eyes?|ears?|noses?|mouths?|jaws?|chins?|necks?|throats?|shoulders?|arms?|forearms?|elbows?|wrists?|hands?|fingers?|thumbs?|chests?|ribs?|backs?|spines?|abdomens?|bell(?:y|ies)|stomachs?|sides?|flanks?|hips?|waists?|groins?|legs?|thighs?|hamstrings?|knees?|shins?|calf|calves|ankles?|foot|feet|toes?|tails?|wings?|paws?|claws?|snouts?|muzzles?|tentacles?)\b",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(50));
}
