using System.Text.RegularExpressions;
internal static partial class Palette
{
    static string Plain(string s)=>Regex.Replace(s.Trim(),@"^(?:an?|some|the) +","",RegexOptions.IgnoreCase);
    static bool Compatible(string text,string alias,bool manual=false){
        var words=Plain(text).Split(' ',StringSplitOptions.RemoveEmptyEntries);
        var brief=Plain(alias).Split(' ',StringSplitOptions.RemoveEmptyEntries);
        if(!manual&&(brief.Length<2||!words[0].Equals(brief[0],StringComparison.OrdinalIgnoreCase)))return false;
        int i=0;
        foreach(var word in words)
            if(word.Equals(brief[i],StringComparison.OrdinalIgnoreCase)&&++i==brief.Length)return true;
        return false;
    }
    static IEnumerable<(Item item,bool brief)> Forms(Item[] items){
        foreach(var r in items){
            yield return (r,false);
            if(string.IsNullOrEmpty(r.Brief))continue;
            var b=r.Brief;
            if(r.ArrowForms||b.Length>150||!Regex.IsMatch(b,@"(?i)\A(?:an?|some) [\w'’-]+(?: [\w'’-]+)*\z")
               ||(!r.AllowShort&&Regex.IsMatch(Plain(b),@"(?i)\Ahip pouch\z"))||!Compatible(r.Text,b,r.AllowShort)
               ||Plain(r.Text).Equals(Plain(b),StringComparison.OrdinalIgnoreCase)
               ||items.Any(x=>!ReferenceEquals(x,r)&&(Compatible(x.Text,b,r.AllowShort)||(!string.IsNullOrEmpty(x.Brief)&&Plain(x.Brief).Equals(Plain(b),StringComparison.OrdinalIgnoreCase)))))
                throw new FormatException("Unsafe or ambiguous brief name: "+b);
            yield return (r with {Text=b,WholePhrase=false,Brief=null},true);
        }
    }
}
