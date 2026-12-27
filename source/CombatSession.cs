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
            var choices=paints.Where(p=>p.Rank>=0).ToArray();
            var next=choices.Length==0?null:new Display(this,choices);
            return ()=>SwitchDisplay(next);
        }

        // The public text hook precedes scripts. Only observe UI additions, and
        // defer Replace until ObservableCollection has finished notifying listeners.
        sealed class Display
        {
            readonly Session owner;
            readonly Action<Action> post;
            readonly (Regex Rx,string Label)[] rules;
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
                rules=paints.Select(p=>(new Regex(p.Pattern,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(50)),p.Number?$" ({p.Rank}/23)":"")).ToArray();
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
                    var hits=new List<(int Start,int End,string Label)>();
                    foreach(var (rx,label) in rules)
                        foreach(Match m in rx.Matches(text)){
                            var g=m.Groups[1];
                            hits.Add((g.Index,g.Index+g.Length,g.Value.Contains('/')?"":label));
                        }
                    if(hits.Count==0)return;
                    hits.Sort((a,b)=>a.Start.CompareTo(b.Start));
                    string result=text;
                    foreach(var h in hits.AsEnumerable().Reverse())result=result.Insert(h.End,h.Label);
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
                                int Shift(int pos)=>hits.Where(h=>h.End<=pos).Sum(h=>h.Label.Length);
                                var part=Clone(span);
                                Set(part,"Start",left+Shift(left));
                                Set(part,"Length",right-left+hits.Where(h=>h.End>left&&h.End<right).Sum(h=>h.Label.Length));
                                parts.Add(part);
                            }
                            foreach(var h in hits){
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
                    list[index]=copy;
                    if(Same((string)Get(row,"Window"),"Combat"))combatHits+=hits.Count;else gameHits+=hits.Count;
                }catch(Exception ex){Fail(ex);}
            }
            static object Clone(object item)=>item.GetType().GetMethod("<Clone>$")!.Invoke(item,null)!;
            static void Set(object item,string key,object value)=>item.GetType().GetProperty(key)!.SetValue(item,value);
        }
    }
}
