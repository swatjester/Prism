using System.Text.Json;
using System.Text.RegularExpressions;
internal static partial class Palette
{
    internal record CombatSettings(bool Enabled,bool Numbers,string[] Stops,string Scope="Result",bool Gradient=false,Effect? Bleed=null,Effect? Stun=null);
    internal record Effect(bool Enabled,string[] Colors);
    // Internal display keys only. Damage numbering always ends at 23.
    const int BloodKey=24,StunKey=28;
    static void ValidateEffect(Effect? e){
        if(e!=null&&(e.Colors==null||e.Colors.Length!=4||e.Colors.Any(c=>c==null||!Regex.IsMatch(c,@"\A#[a-fA-F0-9]{6}\z"))))
            throw new FormatException("Each critical effect needs four #RRGGBB colors.");
    }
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
        ValidateEffect(cfg.Bleed);ValidateEffect(cfg.Stun);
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
            AddColor(i,color,highlight,cfg.Numbers);
        }
        foreach(var (effect,key) in new[]{(cfg.Bleed,BloodKey),(cfg.Stun,StunKey)})
            if(effect?.Enabled==true)
                for(int j=0;j<4;j++)AddColor(key+j,effect.Colors[j],$"(?#PrismEffect_{key+j})(?!)",false);
        void AddColor(int rank,string color,string highlight,bool number){
            for(int shade=0;shade<=(cfg.Gradient?6:0);shade++){
                int Tint(int n){
                    int channel=Convert.ToInt32(color.Substring(n,2),16);
                    return shade<=3?(channel*(88+4*shade)+50)/100:channel+((255-channel)*(shade-3)*10+50)/100;
                }
                string ink=cfg.Gradient?$"#{Tint(1):X2}{Tint(3):X2}{Tint(5):X2}":color;
                string pattern=shade==0?highlight:$"(?#Prism_{rank}_{shade})(?!)";
                output.Add(new Paint(pattern,ink,["main","combat"],"",number,rank,cfg.Scope,shade,cfg.Gradient));
            }
        }
    }
}
