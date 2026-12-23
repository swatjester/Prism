using System.Text.Json;
using System.Text.Json.Nodes;

internal sealed class Startup
{
    int pending=1;
    internal bool Pending=>Volatile.Read(ref pending)!=0;
    internal void Cancel()=>Interlocked.Exchange(ref pending,0);

    internal static bool Enabled(string json){
        using var cfg=JsonDocument.Parse(json);
        var root=cfg.RootElement;
        if(root.ValueKind==JsonValueKind.Array)return false;
        if(root.ValueKind!=JsonValueKind.Object)throw new FormatException("Invalid Prism configuration.");
        if(!root.TryGetProperty("AutoApply",out var enabled))return false;
        return enabled.ValueKind switch {
            JsonValueKind.True=>true, JsonValueKind.False=>false,
            _=>throw new FormatException("AutoApply must be true or false.")
        };
    }

    internal static string? Set(string path,bool enable){
        var original=File.ReadAllText(path);
        var parsed=JsonNode.Parse(original);
        var root=parsed switch {
            JsonArray a=>new JsonObject {["Version"]=6,["Rules"]=a,["Gradients"]=new JsonArray()},
            JsonObject o when o["Version"]?.GetValue<int>() is 6 or 7 or 8 && o["Rules"] is JsonArray=>o,
            _=>throw new FormatException("Unsupported configuration. File unchanged.")
        };
        if(Enabled(original)==enable)return null;
        root["AutoApply"]=enable;
        var updated=root.ToJsonString(new JsonSerializerOptions{WriteIndented=true});
        var backup=path+".before-auto-"+Guid.NewGuid().ToString("N")+".bak";
        var temp=backup+".tmp";
        try{
            File.WriteAllText(temp,updated);
            if(File.ReadAllText(path)!=original)throw new IOException("Configuration changed. Reopen the editor.");
            File.Replace(temp,path,backup);
            if(File.ReadAllText(path)!=updated || Enabled(updated)!=enable)
                throw new IOException("Could not verify the saved preference. Backup: "+backup);
            return backup;
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }

    internal string? Take(Func<string?> read){
        if(Interlocked.Exchange(ref pending,0)==0)return null;
        var json=read();
        if(string.IsNullOrWhiteSpace(json))return null;
        try{return Enabled(json)?json:null;}catch(FormatException){return null;}
    }
}
