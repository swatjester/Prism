using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
internal static partial class Palette
{
    public sealed record Person(string Text,string Prefix,string Suffix,string[] Windows);
    sealed record Group(string Name,bool Enabled,string[] Names,string[] Colors,string Background,bool Sharp,string Prefix,string Suffix,string[] Windows);
    static bool Printable(string? s,int max)=>s!=null&&s.Length<=max&&!s.Any(char.IsControl);
    static void PeopleRules(JsonElement root,List<Paint> output,int quality){
        if(!root.TryGetProperty("People",out var value))return;
        var groups=value.Deserialize<Group[]>();
        if(groups==null||groups.Length>64)throw new FormatException("Expected up to 64 People groups.");
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var g in groups){
            if(g==null||!Printable(g.Name,60)||!Printable(g.Prefix,32)||!Printable(g.Suffix,32)||
                g.Windows==null||g.Windows.Length==0||g.Windows.Any(w=>w is not ("main" or "combat" or "thoughts" or "room"))||
                g.Names==null||g.Names.Length>256||g.Colors==null||g.Background==null)
                throw new FormatException("Invalid People group.");
            if(!g.Enabled)continue;
            foreach(var name in g.Names){
                if(!Printable(name,80)||!Regex.IsMatch(name,@"\A\w(?:.*\w)?\z"))throw new FormatException("Names and phrases must start and end with a letter or digit.");
                if(!seen.Add(name))continue; // First enabled group wins, including individual overrides.
                if(seen.Count>512)throw new FormatException("Limit People to 512 distinct entries.");
                var item=new Item(name,"main",g.Colors,WholePhrase:true,Background:g.Background,Sharp:g.Sharp);
                var paints=Generate(JsonSerializer.Serialize(new{Version=8,Quality=quality,ApplyLimit=4096,Rules=new[]{item}}));
                foreach(var p in paints)output.Add(p with{Windows=g.Windows,Social=name});
                if((g.Prefix!=""||g.Suffix!="")&&g.Windows.Any(w=>w!="room"))
                    output[^1]=output[^1] with{Badge=new(name,g.Prefix,g.Suffix,g.Windows)};
                if(output.Count>4096)throw new FormatException("Too many People highlights.");
            }
        }
    }

    // Bound the partial dialog. Never retain other streams or execute dialog actions.
    internal sealed class FriendCapture {
        string pending="",character="";
        Dictionary<string,string[]> choices=new();
        public string Snapshot(string who)=>who.Length>0&&who==character?JsonSerializer.Serialize(choices):"{}";
        public void Feed(string who,string xml){
            if(character!=who){character=who;pending="";choices.Clear();}
            if(who.Length==0)return;
            const string start="<dialogData",end="</dialogData>";
            if(pending.Length==0&&!xml.Contains('<'))return;
            string data=pending+xml;pending="";
            int at=data.LastIndexOf(start,StringComparison.Ordinal);
            if(at<0){
                int tail=data.LastIndexOf('<');
                if(tail>=0&&data.Length-tail<start.Length&&start.StartsWith(data[tail..],StringComparison.Ordinal))pending=data[tail..];
                return;
            }
            int close=data.IndexOf(end,at,StringComparison.Ordinal);
            int size=(close<0?data.Length:close+end.Length)-at;
            if(size>131072)return;
            string block=data.Substring(at,size);
            int gt=block.IndexOf('>');
            if(gt>=0&&!block[..gt].Contains("befriend",StringComparison.Ordinal))return;
            if(close<0){pending=block;return;}
            try{
                var root=XElement.Parse(block);
                if((string?)root.Attribute("id")!="befriend")return;
                choices.Clear();
                var pairs=new List<(string name,string mood)>();
                foreach(var link in root.Descendants("menuLink").Take(256)){
                    string? id=(string?)link.Attribute("id"),name=(string?)link.Attribute("value");
                    if(id==null||name==null||!Regex.IsMatch(id,@"\Afriend\d+\z")||!Regex.IsMatch(name,@"\A\p{L}[\p{L}'’-]{0,39}\z"))continue;
                    var face=root.Descendants("menuImage").SingleOrDefault(x=>(string?)x.Attribute("id")=="demeanor"+id[6..]);
                    if(face==null||(string?)link.Attribute("exist")!=(string?)face.Attribute("exist"))continue;
                    if((string?)face.Attribute("tooltip") is string mood&&Regex.IsMatch(mood,@"\A[\p{L} -]{1,30}\z"))pairs.Add((name,mood));
                }
                choices=pairs.GroupBy(p=>p.mood).ToDictionary(g=>g.Key,g=>g.Select(p=>p.name).Distinct().ToArray());
            }catch(System.Xml.XmlException){choices.Clear();}catch(InvalidOperationException){choices.Clear();}
        }
    }
}
