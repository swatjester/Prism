using System.Collections;
using System.Reflection;
using System.Text.Json;
internal static partial class Palette
{
    internal sealed partial class Session {
        Dictionary<object,string> labels=new(ReferenceEqualityComparer.Instance);
        static string LabelStamp(object r)=>JsonSerializer.Serialize(new object[]{
            Class(r),Get(r,"Pattern"),Get(r,"Replacement"),Get(r,"CaseSensitive"),
            Get(r,"IsEnabled"),Get(r,"WholeWord"),Get(r,"Scope")});
        bool MyLabel(object r)=>labels.TryGetValue(r,out var saved)&&LabelStamp(r)==saved;
        internal sealed record Swap(Action Verify,Action Publish,Action Restore,Action Finish);
        internal Swap StageLabels(List<Paint> paints){
            var pendingLabels=paints.Where(p=>p.Insert!=null).ToArray();
            if(labels.Count==0&&pendingLabels.Length==0)return new(()=>{},()=>{},()=>{},()=>{});
            var subs=Get(core,"Substitutes");
            var c=Get(core,"Classes");
            bool safe=(bool)Get(subs,"SafetyEnabled");
            if(pendingLabels.Length>0&&!(bool)Get(subs,"Enabled"))
                throw new InvalidOperationException("Enable File > Master Toggles > Substitutes or turn off damage numbers.");
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var t=subs.GetType();
            var snapshot=t.GetField("_snapshot",flags)??throw Unsupported();
            var before=snapshot.GetValue(subs) as object[]??throw Unsupported();
            var list=Get(subs,"Rules") as IList??throw Unsupported();
            if(!ReferenceEquals(list,t.GetField("_rules",flags)?.GetValue(subs))||
               snapshot.IsInitOnly||!snapshot.GetRequiredCustomModifiers().Contains(typeof(System.Runtime.CompilerServices.IsVolatile)))
                throw Unsupported();
            var element=snapshot.FieldType.GetElementType()??throw Unsupported();
            var stage=Activator.CreateInstance(t)??throw Unsupported();
            t.GetProperty("SafetyEnabled")!.SetValue(stage,safe);
            var add=t.GetMethod("AddRule")??throw Unsupported();
            var regex=element.GetField("_regex",flags)??throw Unsupported();
            var next=new Dictionary<object,string>(ReferenceEqualityComparer.Instance);
            var kept=before.Where(r=>!MyLabel(r)).ToList();
            var foreign=kept.Select(r=>(string)Get(r,"Pattern")).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if(pendingLabels.Length>0&&kept.Any(r=>Same(Class(r),Tag)))
                throw new InvalidOperationException("Unowned Prism class substitute. Check Genie Substitutes before enabling numbers.");
            foreach(var p in pendingLabels){
                if(foreign.Contains(p.Insert!))throw new InvalidOperationException("Existing damage substitute preserved. Turn off Prism numbers.");
                var rule=add.Invoke(stage,[p.Insert,$" ({p.Rank}/23)",false,true,Tag,false])!;
                if(regex.GetValue(rule)==null)throw new FormatException("Genie rejected combat numbering.");
                next.Add(rule,LabelStamp(rule));kept.Add(rule);
            }
            var after=Array.CreateInstance(element,kept.Count);
            for(int i=0;i<kept.Count;i++)after.SetValue(kept[i],i);
            var removed=before.Where(MyLabel).ToArray();
            void Verify(){
                if(!ReferenceEquals(Get(core,"Substitutes"),subs)||!ReferenceEquals(Get(subs,"Classes"),c)||
                   !ReferenceEquals(snapshot.GetValue(subs),before)||!list.Cast<object>().SequenceEqual(before,ReferenceEqualityComparer.Instance)
                   ||removed.Any(r=>!MyLabel(r))||safe!=(bool)Get(subs,"SafetyEnabled")||
                   pendingLabels.Length>0&&!(bool)Get(subs,"Enabled"))
                    throw new InvalidOperationException("Substitutes changed. Retry when idle.");
            }
            void Write(Array values){
                list.Clear();
                foreach(var value in values)list.Add(value);
                snapshot.SetValue(subs,values);
            }
            bool started=false;
            void Publish(){Verify();started=true;Write(after);}
            void Restore(){
                if(!started)return;
                var current=snapshot.GetValue(subs);
                if(!ReferenceEquals(current,after)&&!ReferenceEquals(current,before))
                    throw new InvalidOperationException("Concurrent substitute change. Inspect Genie settings.");
                Write(before);
            }
            void Finish(){
                if(!ReferenceEquals(snapshot.GetValue(subs),after))throw new InvalidOperationException("Substitutes changed during repaint.");
                labels=next;
            }
            Verify();
            return new(Verify,Publish,Restore,Finish);
        }
    }
}
