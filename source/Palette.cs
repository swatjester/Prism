using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
internal static partial class Palette
{
    const string Tag="PrismEquip01";
    public record Item(string Text,string Window,string[] Colors,bool ArrowForms=false,bool WholePhrase=false,string Background="",string? Brief=null,bool AllowShort=false,bool Sharp=false);
    public record Paint(string Pattern,string Color,string[] Windows,string Background="",bool Number=false,int Rank=-1,string Area="Result",int Shade=0,bool Gradient=false,Person? Badge=null,string? Social=null);
    public static List<Paint> Generate(string json)=>Generate(json,out _);
    public static List<Paint> Generate(string json,out int limit)
    {
        limit=2048;
        int quality=0;
        var output=new List<Paint>();
        var phrases=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var doc=JsonDocument.Parse(json);
        if(doc.RootElement.ValueKind==JsonValueKind.Object){
            var root=doc.RootElement;

            var version=root.GetProperty("Version").GetInt32();
            if(version is 7 or 8){
                quality=root.GetProperty("Quality").GetInt32();
                limit=root.GetProperty("ApplyLimit").GetInt32();
                if(quality is not (0 or 8 or 16 or 32)||limit is <1 or >4096)
                    throw new FormatException("Invalid quality or application limit.");
            }else if(version!=6)
                throw new FormatException("Unsupported Prism configuration.");
            PeopleRules(root,output,quality);
            CombatRules(root,output);
            json=doc.RootElement.GetProperty("Rules").GetRawText();
        }
        foreach(var (item,brief) in Forms(JsonSerializer.Deserialize<Item[]>(json) ?? throw new FormatException("Expected an array")))
        {
            if(item.Background is null || item.Background!="" && !Regex.IsMatch(item.Background, @"\A#[a-fA-F0-9]{6}\z"))
                throw new FormatException("Use #RRGGBB for the match background.");
            var s=item.Text;
            if(string.IsNullOrWhiteSpace(s)||s.Length>150||s.Any(char.IsControl))
                throw new FormatException("Use 1-150 printable characters");
            if(!phrases.Add(s)) throw new FormatException("Duplicate phrase: "+s);
            string[] windows=item.Window=="*"?[]:(item.Window??"").Split(',');
            if(windows.Any(w=>w is not ("room" or "main" or "backpack")) ||
                windows.Distinct().Count()!=windows.Length)
                throw new FormatException("Select main, room, backpack, a comma-separated combination or *.");
            if(item.Colors.Length is <1 or >10 || item.Colors.Any(c=>!Regex.IsMatch(c,@"\A#[a-fA-F0-9]{6}\z")))
                throw new FormatException("Use 1-10 #RRGGBB colors");
            if(item.ArrowForms){
                if(item.Colors.Length!=1 || !Regex.IsMatch(s,@"(?i)^[\p{L}\p{N}]+(?:[ -][\p{L}\p{N}]+)* arrows?$"))
                    throw new FormatException("Arrow variants require a solid color and a phrase ending in arrow or arrows.");
                var stem=string.Join("[ -]",s[..s.LastIndexOf(' ')].Split(' ','-'));
                output.Add(new(@"\b"+stem+@" arrows?\b",item.Colors[0],windows,item.Background));
                continue;
            }
            var colors=item.Colors.Select(c=>Convert.ToInt32(c[1..],16)).ToArray();
            var offsets=StringInfo.ParseCombiningCharacters(s).Append(s.Length).ToArray();
            var letters=Enumerable.Range(0,offsets.Length-1).Where(i=>!char.IsWhiteSpace(s,offsets[i])).ToArray();
            string Esc(string t)=>Regex.Escape(t).Replace(@"\ "," ");
            string Bound(string pattern){
                // Match a complete list entry. Only the item captures get painted.
                if(brief)return @"(?:^|\bsee |, (?:and )?|\band )"+pattern+@"(?=, | and (?:an?|some) |\.?$)";
                if(!item.WholePhrase)return pattern;
                if(!Regex.IsMatch(s,@"^\w")||!Regex.IsMatch(s,@"\w$"))
                    throw new FormatException("Whole phrases must begin and end with word characters.");
                return @"\b"+pattern+@"\b";
            }
            if(colors.Length==1){
                output.Add(new(Bound("("+Esc(s)+")"),item.Colors[0],windows,item.Background));
                continue;
            }
            // Genie paints all capturing groups with the rule's foreground.
            // Coalesce repeated shades without changing grapheme positions.
            var groups=new Dictionary<string,HashSet<int>>();
            bool mirror=colors.SequenceEqual(colors.Reverse());
            int last=Math.Max(1,letters.Length-1);
            for(int j=0;j<letters.Length;j++){

                double x=(double)j*(colors.Length-1)/last;
                // Fold symmetric gradients before quantizing so the center stop survives.
                if(quality>0 && (mirror ? (letters.Length+1)/2 : letters.Length)>quality){
                    int position=mirror?2*Math.Min(j,last-j):j;
                    int bucket=(2*position*(quality-1)+last)/(2*last);
                    x=(double)bucket*(colors.Length-1)/((quality-1)*(mirror?2:1));
                }
                // Nearest stop, with midpoint ties going to the even index as in the editor.
                if(item.Sharp)x=Math.Round(x);
                int k=(int)x, next=Math.Min(k+1,colors.Length-1);
                int Channel(int shift)=>(int)Math.Round(((colors[k]>>shift)&255)*(1-(x-k))+((colors[next]>>shift)&255)*(x-k));
                var color=$"#{Channel(16):X2}{Channel(8):X2}{Channel(0):X2}";
                if(!groups.TryGetValue(color,out var indices)) groups[color]=indices=new();
                indices.Add(letters[j]);
            }
            // Cover spaces too when painting a continuous backing.
            if(item.Background!="")
                for(int i=0;i<offsets.Length-1;i++)
                    if(char.IsWhiteSpace(s,offsets[i])) groups.First().Value.Add(i);
            foreach(var (color,indices) in groups){
                var pattern=new System.Text.StringBuilder();
                for(int i=0;i<offsets.Length-1;i++){
                    string token=Esc(s[offsets[i]..offsets[i+1]]);
                    pattern.Append(indices.Contains(i)?"("+token+")":token);
                }
                output.Add(new(Bound(pattern.ToString()),color,windows,item.Background));
            }
        }
        if(output.Count ==0)throw new FormatException("Expected 1 or more generated highlights. Use /prism clear to remove all.");
        if(output.Select(x=>x.Pattern).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=output.Count)
            throw new FormatException("Duplicate generated pattern.");
        return output;
    }
}
