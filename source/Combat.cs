using System.Text.Json;
using System.Text.RegularExpressions;
internal static partial class Palette
{
    internal record CombatSettings(bool Enabled,bool Numbers,string[] Stops,string Scope="Result",bool Gradient=false);
    // DR severity ranks, not raw health loss. See https://elanthipedia.play.net/Combat
    internal static readonly string[] Ranks=[
        "(?:benign|brushing|gentle|glancing|grazing|harmless|ineffective|skimming) (?:hit|strike|blow)",
        "light hit","good hit","good strike","solid hit","hard hit","strong hit","heavy strike",
        "very heavy hit","extremely heavy hit","powerful strike","massive strike","awesome strike",
        "vicious strike","earth-shaking strike","demolishing hit","spine-rattling strike",
        "devastating hit","devastating hit","overwhelming strike","obliterating hit",
        "annihilating strike","cataclysmic strike","apocalyptic strike"];
    static void CombatRules(JsonElement root,List<Paint> output){
        if(!root.TryGetProperty("Combat",out var node))return;
        var cfg=node.Deserialize<CombatSettings>()??throw new FormatException("Invalid Combat settings.");
        if(cfg.Stops==null||cfg.Stops.Length!=6||cfg.Stops.Any(x=>x==null||!Regex.IsMatch(x,@"\A#[a-fA-F0-9]{6}\z")))
            throw new FormatException("Combat requires six #RRGGBB stops.");
        if(cfg.Scope is not ("Result" or "Phrase" or "Location"))throw new FormatException("Unknown combat scope.");
        if(!cfg.Enabled)return;
        int[] knots=[0,5,10,15,20,23];
        const string prefix=@"\b(?:land(?:s|ing|ed)?|deliver(?:s|ing|ed)?|score(?:s|d)?|scoring|deal(?:s|ing)?|dealt)\s+an?\s+";
        const string mark=@"\s*\(That['’]ll leave a mark!\)";
        const string noNumber=@"(?!\s*[\[(]\d+\s*/\s*\d+[\])])";
        for(int i=0;i<Ranks.Length;i++){
            int k=Array.FindIndex(knots,1,n=>n>=i);
            int width=knots[k]-knots[k-1],pos=i-knots[k-1];
            int Channel(int n){
                int Read(int j)=>Convert.ToInt32(cfg.Stops[j].Substring(n,2),16);
                return (Read(k-1)*(width-pos)+Read(k)*pos+width/2)/width;
            }
            string color=$"#{Channel(1):X2}{Channel(3):X2}{Channel(5):X2}";
            var phrase=Ranks[i];
            int cut=phrase.LastIndexOf(' ');
            string label=$@"(?:\({i}/23\)|\[{i}/23\])";
            string painted=phrase[..cut]+@"(?:\s+"+label+@")?\s+"+phrase[(cut+1)..]+@"\b(?:\s+"+label+")?";
            string qualifier=i==17?"(?!"+mark+")":i==18?"(?="+mark+")":"";
            string highlight=prefix+"("+painted+")"+noNumber+qualifier;
            for(int shade=0;shade<=(cfg.Gradient?6:0);shade++){
                int Tint(int channel)=>shade<=3?(channel*(88+4*shade)+50)/100:
                    channel+((255-channel)*(shade-3)*10+50)/100;
                string ink=cfg.Gradient?$"#{Tint(Channel(1)):X2}{Tint(Channel(3)):X2}{Tint(Channel(5)):X2}":color;
                string pattern=shade==0?highlight:$"(?#Prism_{i}_{shade})(?!)";
                output.Add(new Paint(pattern,ink,["main","combat"],"",cfg.Numbers,i,cfg.Scope,shade,cfg.Gradient));
            }
        }
    }
}
