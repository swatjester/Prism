using System.Reflection;
internal static partial class Palette
{
    // Invoke only on the owning thread. Genie5 publishes a volatile array for
    // renderer reads, separate from its mutable list. No per-rule live updates.
    static void Replace(object engine,List<Paint> paints,Action repaint,Session session,Session.Review? review)
    {
        var t=engine.GetType();
        var element=t.GetMethod("AddRule")?.ReturnType ?? throw Unsupported();
        typeof(Palette).GetMethod(nameof(Commit),BindingFlags.NonPublic|BindingFlags.Static)!
            .MakeGenericMethod(element).Invoke(null,[engine,paints,repaint,session,review]);
    }
    static Exception Unsupported()=>new NotSupportedException("Unsupported Genie5 highlight layout. No changes made.");
    static void Commit<T>(object engine,List<Paint> paints,Action repaint,Session session,Session.Review? review) where T:class
    {
        const BindingFlags privateInstance=BindingFlags.NonPublic|BindingFlags.Instance;
        var t=engine.GetType();
        var field=t.GetField("_snapshot",privateInstance) ?? throw Unsupported();
        var live=t.GetField("_rules",privateInstance)?.GetValue(engine) as List<T> ?? throw Unsupported();
        var before=field.GetValue(engine) as T[] ?? throw Unsupported();
        var snapshot=t.GetProperty("RuleSnapshot") ?? throw Unsupported();
        var regexField=typeof(T).GetField("_regex",privateInstance) ?? throw Unsupported();
        var safety=t.GetProperty("SafetyEnabled") ?? throw Unsupported();
        var safe=(bool)safety.GetValue(engine)!;
        if(field.IsInitOnly || field.FieldType!=typeof(T[]) ||
           !field.GetRequiredCustomModifiers().Contains(typeof(System.Runtime.CompilerServices.IsVolatile)))
            throw Unsupported();
        var add=t.GetMethod("AddRule")!;
        var args=add.GetParameters();
        if(args.Length!=10||args[9].Name!="windows") throw Unsupported();
        var regex=Enum.Parse(args[3].ParameterType,"Regex");
        var stage=Activator.CreateInstance(t) ?? throw Unsupported();
        safety.SetValue(stage,safe);
        session.Validate(before,paints,review);
        bool Own(T r)=>session.Mine(r)||review?.Candidates.ContainsKey(r)==true;
        var removing=before.Where(Own).ToArray();
        var retained=before.Where(r=>!Own(r)).ToList();

        var incoming=new List<T>();
        foreach(var p in paints){
            var rule=(T)add.Invoke(stage,[p.Pattern,p.Color,p.Background,regex,false,true,Tag,"","",p.Windows])!;
            if(regexField.GetValue(rule)==null)throw new FormatException("Genie rejected "+p.Pattern);
            if(p.Rank>=0)regexField.SetValue(rule,new CombatInk(p));
            incoming.Add(rule);
        }
        // Give People the first string-color pass without moving existing equipment
        // ahead of the user's own rules. Only live, unchanged references qualify.
        int at=Array.FindIndex(before,r=>Own(r)&&!session.People.Contains(r));
        int slot=at<0?retained.Count:before.Take(at).Count(r=>!Own(r));
        var priority=new HashSet<object>(ReferenceEqualityComparer.Instance);
        for(int i=0;i<incoming.Count;i++)if(paints[i].Social!=null)priority.Add(incoming[i]);
        retained.InsertRange(slot,incoming.Where(r=>!priority.Contains(r)));
        retained.InsertRange(0,incoming.Where(r=>priority.Contains(r)));
        var after=retained.ToArray();
        var next=Session.Prepare(incoming.Cast<object>());
        var switchDisplay=session.StageDisplay(paints);
        var classes=(t.GetProperty("Classes")??throw Unsupported()).GetValue(engine);
        var ct=classes?.GetType();
        bool create=classes!=null && incoming.Count>0 &&
            !((IEnumerable<string>)ct!.GetProperty("Names")!.GetValue(classes)!).Contains(Tag,StringComparer.OrdinalIgnoreCase);
        var remove=ct?.GetMethod("Remove",[typeof(string)]);
        if(create && remove==null)throw Unsupported();
        void Verify(){
            session.Validate(before,paints,review);
            if(removing.Any(r=>!Own(r))||!session.Current()||!ReferenceEquals(snapshot.GetValue(engine),before) ||
               !live.SequenceEqual(before,ReferenceEqualityComparer.Instance) ||
               !ReferenceEquals(t.GetProperty("Classes")!.GetValue(engine),classes) ||
               safe!=(bool)safety.GetValue(engine)!)
                throw new InvalidOperationException("Highlights changed. Retry when idle.");
        }
        Verify();
        live.EnsureCapacity(after.Length);
        bool started=false;
        try{
            if(create)session.Create();
            Verify();
            started=true;
            live.Clear();
            live.AddRange(after);
            field.SetValue(engine,after);
            repaint();
            if(removing.Any(r=>!Own(r))||!session.Current()||!ReferenceEquals(field.GetValue(engine),after))
                throw new InvalidOperationException("Context changed during repaint. Check baseline.");
            switchDisplay();
            session.Published(next);session.People=priority;
        }catch(Exception failure){
            if(started){
                var current=field.GetValue(engine);
                if(!ReferenceEquals(current,after)&&!ReferenceEquals(current,before))
                    throw new InvalidOperationException("Concurrent Genie edit during repaint. Check backup before retrying.");
                live.Clear();
                live.AddRange(before);
                field.SetValue(engine,before);
            }

            if(started)try{repaint();}catch{ /* renderer may need refresh */ }
            throw new InvalidOperationException("Replacement cancelled. "+failure.GetBaseException().Message);
        }
    }
}
