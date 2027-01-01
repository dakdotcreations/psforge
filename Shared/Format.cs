namespace Workshop;
public static class Format
{
    public static string Money(decimal d)=>d.ToString("#,0.##",System.Globalization.CultureInfo.InvariantCulture);
    public static string Initial(string s)=>string.IsNullOrWhiteSpace(s)?"W":s.Trim()[..1].ToUpperInvariant();
    public static string Day(string d)=>d.Length>10?d[..10]:d;
    public static string BandText(Rate r)=>$"{r.LowH} × {r.LowL} to {r.HighH} × {r.HighL} m";
    public static bool Same(string a,string b)=>string.Equals(a.Trim(),b.Trim(),StringComparison.OrdinalIgnoreCase);
}
