using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Workshop;

public interface IPlatformService
{
    string Load();
    bool Save(string json, int revision);
    string Excel(string json);
    Task SharePdfAsync();
    Task<string?> CapturePhotoAsync();
    void SetCaption(string company, string user, bool dark);
}

public class Entity
{
    public string Id {get;set;} = Guid.NewGuid().ToString();
    public string Name {get;set;} = "";
    [JsonExtensionData] public Dictionary<string,JsonElement>? Extra {get;set;}
}
public class Person : Entity
{
    public string Phone {get;set;}="";
    public string Email {get;set;}="";
    public string Notes {get;set;}="";
    public string Number {get;set;}="";
    public string Photo {get;set;}="";
}
public class Account : Person
{
    public string Role {get;set;}="Operator";
    public bool Active {get;set;}=true;
    public string Digest {get;set;}="";
    public string Salt {get;set;}="";
    public string Hash(string password) => Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(
        Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(Salt.Length==0?Id:Salt),
        600000,HashAlgorithmName.SHA256,32));
    public void Reset(string password){
        Require(password.Length>=10,"Use at least 10 characters.");
        Salt=Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
        Digest=Hash(password);
    }
    public static void Require(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
}
public class Rate : Entity
{
    public string Family {get;set;}="";
    public string Code {get;set;}="";
    public string Unit {get;set;}="Piece";
    public decimal LowH {get;set;}=1;
    public decimal LowL {get;set;}=1;
    public decimal HighH {get;set;}=1;
    public decimal HighL {get;set;}=1;
    public decimal Fabrication {get;set;}
    public decimal Spraying {get;set;}
    public bool Active {get;set;}=true;
    public bool Used {get;set;}
    public bool Fits(decimal h,decimal l)=>h>=LowH&&h<=HighH&&l>=LowL&&l<=HighL;
    public string Problem(){
        if(LowH>HighH)return "Minimum height exceeds maximum height.";
        if(LowL>HighL)return "Minimum length exceeds maximum length.";
        if(LowH<0||LowL<0||HighH<=0||HighL<=0)return "Use non-negative limits and positive maximums.";
        if(Fabrication<0||Spraying<0||Fabrication+Spraying==0)return "Enter at least one positive rate. Rates cannot be negative.";
        return "";
    }
}
public class Share : Entity { public decimal Amount {get;set;} }
public class Item : Entity
{
    public string Type {get;set;}="Metal works";
    public string Section {get;set;}="Metal works";
    public string Code {get;set;}="";
    public string Family {get;set;}="";
    public string Unit {get;set;}="";
    public string Reason {get;set;}="";
    public string By {get;set;}="";
    public Rate Band {get;set;}=new();
    public decimal Height {get;set;}
    public decimal Length {get;set;}
    public int Qty {get;set;}=1;
    public decimal Units {get;set;}
    public decimal FabricationRate {get;set;}
    public decimal SprayingRate {get;set;}
    public decimal Fabrication {get;set;}
    public decimal Spraying {get;set;}
    public List<Share> FabricationShares {get;set;}=[];
    public List<Share> SprayingShares {get;set;}=[];
    public string? FabricationDone {get;set;}
    public string? SprayingDone {get;set;}
    public decimal Total(bool fab)=>fab?Fabrication:Spraying;
    public List<Share> Shares(bool fab)=>fab?FabricationShares:SprayingShares;
    public string? Done(bool fab)=>fab?FabricationDone:SprayingDone;
    public void Price(Rate r,bool fab,bool spray,decimal? f,decimal? s){
        Account.Require(r.Active&&Family==r.Family&&Height>0&&Length>0&&Qty>0&&r.Fits(Height,Length),"Choose measurements within an active band.");
        Account.Require(fab||spray,"Include a service.");
        Account.Require((!fab||f==null||f==r.Fabrication)&&(!spray||s==null||s==r.Spraying)||!string.IsNullOrWhiteSpace(Reason),"Explain the rate override.");
        Band=Workspace.Copy(r); Code=r.Code;
        Units=Qty*(Unit=="Piece"?1:Unit=="Metre"?Length:Height*Length);
        FabricationRate=f??r.Fabrication; SprayingRate=s??r.Spraying;
        Fabrication=fab?Math.Round(Units*FabricationRate,MidpointRounding.AwayFromZero):0;
        Spraying=spray?Math.Round(Units*SprayingRate,MidpointRounding.AwayFromZero):0;
        Account.Require((!fab||Fabrication>0)&&(!spray||Spraying>0),"Set a positive price or switch off the unpriced service.");
    }
    public void Divide(bool fab){
        var group=Shares(fab);
        if(group.Count==0)return;
        var whole=Math.Floor(Total(fab)/group.Count);
        for(int n=0;n<group.Count;n++)group[n].Amount=whole+(n<Total(fab)-whole*group.Count?1:0);
    }
    public void Validate(bool fab){
        var group=Shares(fab);
        Account.Require(group.Count>0&&group.All(a=>a.Amount>0&&a.Amount==Math.Truncate(a.Amount))&&group.Select(a=>a.Id).Distinct().Count()==group.Count&&group.Sum(a=>a.Amount)==Total(fab),"Assign distinct workers and split the entire service amount in whole UGX.");
    }
}
public class Project : Entity
{
    public string Status {get;set;}="Draft";
    public string Date {get;set;}=DateTime.Today.ToString("yyyy-MM-dd");
    public string Client {get;set;}="";
    public decimal Materials {get;set;}
    public decimal Transport {get;set;}
    public decimal Installation {get;set;}
    public decimal Overhead {get;set;}
    public decimal Margin {get;set;}
    public List<Item> Items {get;set;}=[];
    public decimal Estimate()=>Materials+Transport+Installation+Overhead+Items.Sum(i=>i.Fabrication+i.Spraying);
    public decimal Quote()=>Math.Round(Estimate()/(1-Margin/100m),MidpointRounding.AwayFromZero);
}
public class Payment : Entity
{
    public string Kind {get;set;}="Payment";
    public string Owner {get;set;}="";
    public string By {get;set;}="";
    public string Note {get;set;}="";
    public string Date {get;set;}=DateTime.Now.ToString("O");
    public decimal Amount {get;set;}
}
public class Workspace
{
    public int Rev {get;set;}
    public string Company {get;set;}="";
    public string ShortName {get;set;}="";
    public string Contact {get;set;}="";
    public string Email {get;set;}="";
    public string Phone {get;set;}="";
    public string Logo {get;set;}="";
    public string Terms {get;set;}="";
    public string Theme {get;set;}="Neutral";
    public string Mode {get;set;}="System";
    public string Template {get;set;}="Letterhead";
    public List<Account> Users {get;set;}=[];
    public List<Person> Clients {get;set;}=[];
    public List<Person> Staff {get;set;}=[];
    public List<Rate> Rates {get;set;}=[];
    public List<Project> Projects {get;set;}=[];
    public List<Payment> Payments {get;set;}=[];
    public static JsonSerializerOptions Json {get;}=new(JsonSerializerDefaults.Web);
    public static T Copy<T>(T value)=>JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value,Json),Json)!;
    public static Workspace Read(string json){
        var w=JsonSerializer.Deserialize<Workspace>(json,Json)!;
        if(w.Company=="DotForge"&&w.ShortName=="")w.Company="";
        foreach(var r in w.Rates)r.Used|=w.Projects.SelectMany(p=>p.Items).Any(i=>i.Band.Id==r.Id);
        int seq=1;
        foreach(var person in w.Staff.Where(x=>x.Number==""))person.Number=w.NextNumber(ref seq);
        return w;
    }
    public string NextNumber(ref int n){
        var taken=Staff.Select(s=>s.Number).ToHashSet(StringComparer.OrdinalIgnoreCase);
        while(taken.Contains($"EMP-{n:000}"))n++;
        return $"EMP-{n++:000}";
    }
    public void PutRate(Rate r){
        Account.Require(!Rates.Any(a=>a.Id==r.Id&&a.Used),"Used rates are locked. Create a revision.");
        Account.Require(r.Problem()=="",r.Problem());
        Account.Require(r.Code.Trim()!=""&&r.Family.Trim()!="","Enter a family and class.");
        foreach(var old in Rates.Where(x=>x.Code.Equals(r.Code,StringComparison.OrdinalIgnoreCase)))old.Active=false;
        Rates.RemoveAll(x=>x.Id==r.Id);r.Active=true;Rates.Add(r);
    }
    public decimal Paid(string id)=>Payments.Where(x=>x.Owner==id&&x.Kind!="Expense").Sum(x=>x.Amount);
    public decimal Spent(string id)=>Payments.Where(x=>x.Owner==id&&x.Kind=="Expense").Sum(x=>x.Amount);
    public IEnumerable<(string Date,string Label,decimal Amount)> Earnings(string id){
        foreach(var p in Projects)foreach(var i in p.Items)foreach(bool fab in new[]{true,false})
            if(i.Done(fab) is string day)foreach(var s in i.Shares(fab).Where(x=>x.Id==id))
                yield return(day,p.Name+" / "+i.Name+(fab?" / Fabrication":" / Spraying"),s.Amount);
    }
    public decimal Balance(Person person)=>Earnings(person.Id).Sum(x=>x.Amount)-Paid(person.Id);
}
