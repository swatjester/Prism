using Genie.Plugins;
using static Palette;

public sealed class Prism : IGeniePlugin
{
    public string Id => "prism";
    public string Name => "Prism";
    public string Version => "0.9.13-social";
    public string Author => "Codex";
    public string Description => "Per-letter equipment highlights. Type /prism help.";
    public string MinHostVersion => "5.0.0";
    public bool Enabled {get;set;} = true;
    IPluginHost host = null!;
    Session session=null!;
    public void Initialize(IPluginHost h){host=h;session=new Session(h);ShowHelp();}
    void ShowHelp(){
        host.Echo($"[Prism {Version}] Equipment and people");
        host.Echo("/prism check — Validate saved rules and check live conflicts.");
        host.Echo("/prism recover — Preview legacy highlight recovery.");
        host.Echo("/prism apply — Apply saved colors to this session.");
        host.Echo("/prism edit — Edit colors, People & alerts and auto-apply.");
        host.Echo("/prism auto [on|off] — Check or save auto-apply, even offline.");
        host.Echo("/prism clear — Remove this session’s Prism highlights.");
        host.Echo("/prism baseline — Show highlight counts and class states.");
    }
    readonly Startup startup=new();
    static string ConfigPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"GeniePrism.json");
    static string EditorPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GeniePrism","Editor.html");
    public void Shutdown(){
        startup.Cancel();
        try{if(session?.CanUnload==true)Install([]);}
        catch(Exception e){host.Echo("[Prism] Unload cleanup failed. Check /prism baseline after reload. "+e.GetBaseException().Message);}
        finally{session?.Dispose();}
    }
    static string MissingConfig(string path)=>"No saved configuration at "+path+". Use /prism edit, add a rule and Save. Use Copy Path and paste into File name. If you already saved elsewhere, copy your JSON here. Then run /prism check.";
    string ReadConfig(){
        string json;
        try{json=File.ReadAllText(ConfigPath);}
        catch(FileNotFoundException){throw new FileNotFoundException(MissingConfig(ConfigPath));}
        host.Echo($"[Prism] Config {Digest(json)[..12]} · modified {File.GetLastWriteTimeUtc(ConfigPath):yyyy-MM-dd HH:mm:ss} UTC · {ConfigPath}");
        return json;
    }
    public string OnGameText(string text,string stream)=>text;
    readonly FriendCapture friends=new();
    public void OnXml(string xml){
        if(Enabled)lock(friends)friends.Feed(host.State.CharacterName??"",xml);
    }
    string FriendSnapshot(){lock(friends)return friends.Snapshot(host.State.CharacterName??"");}
    public void OnCommandSent(string command){}
    public void OnVariableChanged(string name,string value){}
    // Run on the same Genie event loop as manual input, after profile loading.
    public void OnPrompt(){
        if(!Enabled)return;
        try{
            var json=startup.Take(()=>File.Exists(ConfigPath)?File.ReadAllText(ConfigPath):null);
            if(json!=null)ChangeRules("apply",json,true);
        }catch(Exception e){host.Echo("[Prism] Auto-apply failed. "+e.GetBaseException().Message);}
    }
    static string NonEmpty(string path){
        var text=File.ReadAllText(path);
        return string.IsNullOrWhiteSpace(text)?"INVALID EMPTY FILE":text;
    }
    public static string Render(string xml,string json,string people="{}")
    {
        using var reader=new StreamReader(typeof(Prism).Assembly.GetManifestResourceStream("Editor.html")!);
        static string Encode(string s)=>Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s));
        return reader.ReadToEnd().Replace("__FRIENDS__",Encode(people)).Replace("__CAT__",Encode(xml)).Replace("__OLD__",Encode(json)).Replace("__CONFIG_PATH__",Encode(ConfigPath));
    }
    public string? OnInput(string input)
    {
        var words=input.Trim().Split(' ',2,StringSplitOptions.RemoveEmptyEntries);
        if(words.Length==0||!words[0].Equals("/prism",StringComparison.OrdinalIgnoreCase))return input;
        var path=ConfigPath;
        try{
            var op=words.Length==2?words[1].Trim().ToLowerInvariant():"help";
            if(op is "auto" or "auto status" or "auto on" or "auto off"){
                if(!File.Exists(path)){
                    host.Echo("[Prism] "+MissingConfig(path));
                    return null;
                }
                if(op is "auto on" or "auto off"){
                    var backup=Startup.Set(path,op=="auto on");
                    if(backup!=null)host.Echo("[Prism] Backup: "+backup);
                }
                var enabled=Startup.Enabled(ReadConfig());
                host.Echo($"[Prism] Saved auto-apply {(enabled?"ON":"OFF")} · {path}");
                host.Echo(startup.Pending?"[Prism] Startup check pending at first prompt.":
                    "[Prism] Startup check finished or canceled. Setting takes effect next load.");
                return null;
            }
            if(op=="baseline"){
                foreach(var line in session.Baseline())host.Echo("[Prism] "+line);
                return null;
            }
            if(op=="edit"){
                var config=host.GetType().GetProperty("Config")?.GetValue(host);
                var root=config?.GetType().GetProperty("DataRoot")?.GetValue(config) as string
                    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Genie5");
                var catalog=Path.Combine(root,"InventoryView.xml");
                string xml="";
                try{if(File.Exists(catalog))xml=File.ReadAllText(catalog);}catch(IOException){host.Echo("[Prism] Catalog busy. Use Load XML.");}
                var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GeniePrism");
                Directory.CreateDirectory(folder);
                var page=Path.Combine(folder,"Editor.html");
                var exists=File.Exists(path);
                File.WriteAllText(page,Render(xml,exists?NonEmpty(path):"",FriendSnapshot()));
                if(!exists)host.Echo("[Prism] "+MissingConfig(path));
                host.Echo("[Prism] Local editor "+page+" · catalog "+catalog);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(page){UseShellExecute=true});
                return null;
            }
            if(op=="recover"||op.StartsWith("recover ",StringComparison.Ordinal)){
                string json=ReadConfig();
                var paints=Generate(json,out int limit);
                if(paints.Count>limit)throw new InvalidOperationException("Saved configuration exceeds apply limit. Nothing changed.");
                var (h,repaint)=Engine();
                if(op=="recover"){
                    string? Prior(){
                        string backup=path+".recovery";
                        return File.Exists(backup)?File.ReadAllText(backup):Session.EditorSnapshot(EditorPath);
                    }
                    host.Echo("[Prism] "+session.Preview(h,json,paints,Prior));
                }else{
                    startup.Cancel();
                    var result=session.Confirm(h,json,paints,op[8..].Trim(),repaint);
                    host.Echo($"[Prism] recover OK ({paints.Count} rules) · {result}");
                }
                return null;
            }
            if(op is not ("apply" or "clear" or "check")){
                ShowHelp();return null;
            }
            if(op is "clear" or "apply")startup.Cancel();
            ChangeRules(op,op=="clear"?"":ReadConfig(),false);
        }catch(Exception e){host.Echo("[Prism] "+e.GetBaseException().Message);}
        return null;
    }
    void ChangeRules(string op,string json,bool automatic){
            int limit=2048;
            List<Paint> rules=op=="clear"?[]:Generate(json,out limit);
            if(rules.Count>limit){
                host.Echo($"[Prism] {rules.Count} highlights exceed apply limit {limit}. No changes. Lower quality or adjust the limit in /prism edit.");
                return;
            }
            if(rules.Count>256)host.Echo("[Prism] Large set. Watch for slow scrolling. Use /prism clear if needed.");
            if(op=="check")session.Check(rules);
            session.ReportNames(rules,host.Echo);
            if(rules.Any(p=>p.Rank>=0))host.Echo($"[Prism] Game + Combat severity 0–23 · numbers {(rules.Any(p=>p.Number)?"on":"off")} · check /prism baseline for display status.");
            var result=op=="check"?"Validated only.":Install(rules);
            if(op!="clear"){
                int Count(string id)=>rules.Count(r=>r.Windows.Length==0||r.Windows.Contains(id));
                result+=$" Scope counts (not hits): Game {Count("main")}, Room {Count("room")}, Inventory {Count("backpack")}.";
            }
            host.Echo($"[Prism] {(automatic?"auto-apply":op)} OK ({rules.Count} rules) · {result}");
    }
    // The plugin contract has no style API. Resolve the running client's
    // public highlight engine only when explicitly asked to change rules.
    static (object,Action) Engine()
    {
        var ui=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Genie.App.Highlighting.UserHighlights")).FirstOrDefault(t=>t!=null);
        var engine=ui?.GetProperty("Engine")?.GetValue(null)??throw new Exception("Connect first. Genie5 highlight engine unavailable.");
        var notify=ui!.GetMethod("NotifyRulesChanged",Type.EmptyTypes)
            ?? throw new NotSupportedException("Missing Genie repaint hook.");
        return (engine,()=>notify.Invoke(null,null));
    }
    string Install(List<Paint> rules){
        var (engine,repaint)=Engine();
        return session.Change(engine,rules,repaint);
    }
}
