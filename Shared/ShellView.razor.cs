using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Text.Json;
using static Workshop.Account;
using static Workshop.Format;
namespace Workshop;
public partial class ShellView
{
    [Inject] public IPlatformService Platform {get;set;}=null!;
    [Inject] public IJSRuntime JS {get;set;}=null!;
    Workspace db=new(),brand=new();
    Account? me;
    Account account=new();
    Person person=new();
    Project draft=new();
    Item line=new();
    Payment entry=new();
    Rate rate=new();
    ItemEditor? editor;
    string page="Overview",dialog="",error="",notice="",login="",pass="",id="",search="",template="",mode="",theme="";
    bool systemDark,compact,mobile,history,revision,existing,busy,failed;
    bool Dark=>db.Mode=="Dark"||db.Mode=="System"&&systemDark;
    bool Admin=>me?.Role=="Administrator";
    bool Write=>Admin||me?.Role=="Operator";
    bool Setup=>db.Users.Count==0;
    string Brand=>db.ShortName!=""?db.ShortName:db.Company!=""?db.Company:"Workspace";
    Project Job=>db.Projects.First(p=>p.Id==id);
    Person Worker=>db.Staff.First(p=>p.Id==id);
    string Client(Project p)=>db.Clients.FirstOrDefault(c=>c.Id==p.Client)?.Name??"Unknown client";
    IEnumerable<Project> Active=>db.Projects.Where(p=>p.Status!="Cancelled");
    IEnumerable<string> Sections=>new[]{"Overview","Projects","Clients","Employees","Rates"}.Concat(Admin?new[]{"Company","Users"}:Array.Empty<string>()).Append("Appearance");
    bool Matches(string s)=>s.Contains(search,StringComparison.OrdinalIgnoreCase);
    string CurrentPage=>page switch{"Project" or "Quotation" or "Costing"=>"Projects","Statement"=>"Employees",_=>page};
    protected override void OnInitialized(){
        try{db=Workspace.Read(Platform.Load());template=db.Template;}
        catch(Exception ex){failed=true;error="Unable to open data. No changes saved. "+ex.Message;}
    }
    protected override async Task OnAfterRenderAsync(bool firstRender){
        if(firstRender){systemDark=await JS.InvokeAsync<bool>("systemDark");Caption();StateHasChanged();}
    }
    void Caption()=>Platform.SetCaption(Brand,me==null?"":me.Name+"   ·   "+me.Role,Dark);
    void Navigate(string target,string key=""){
        filter="";page=target;id=key;mobile=false;search=error=notice=dialog="";template=db.Template;
        if(target=="Company"){brand=new(){Company=db.Company,ShortName=db.ShortName,Phone=db.Phone,Contact=db.Contact,Email=db.Email,Logo=db.Logo,Terms=db.Terms,Template=db.Template};}
        theme=db.Theme; mode=db.Mode;
    }
    void Close(){dialog=error=pass="";}
    void Open(string name){dialog=name;error=notice=pass="";}
    static void Replace<T>(List<T> list,T obj) where T:Entity {
        int ix=list.FindIndex(x=>x.Id==obj.Id);
        if(ix>=0)list[ix]=obj;else list.Add(obj);
    }
    void Change(Action operation,string message="Saved"){
        if(busy||failed)return;
        busy=true;
        var previous=JsonSerializer.Serialize(db,Workspace.Json);
        var who=me?.Id;
        try{
            Require(Write||Setup||page=="Appearance"&&me!=null,"You need permission to change this record.");
            operation();
            var rev=db.Rev++;
            Require(Platform.Save(JsonSerializer.Serialize(db,Workspace.Json),rev),"Another window changed this workspace. Reopen the application.");
            Close();notice=message;
        }catch(Exception ex){
            db=Workspace.Read(previous);me=db.Users.FirstOrDefault(a=>a.Id==who);
            error=ex.Message;notice="";
        }finally{busy=false;}
        Caption();
    }
    void SignIn(){
        var u=db.Users.FirstOrDefault(x=>x.Active&&(Same(x.Name,login)||x.Email!=""&&Same(x.Email,login)));
        if(u==null||u.Hash(pass)!=u.Digest){error="Check your login details or contact the administrator.";return;}
        me=u;pass=login="";Navigate("Overview");Caption();
    }
    void SignOut(){me=null;account=new();pass=login="";Navigate("Overview");Caption();}
    static void Email(string s,bool required=false){
        Require(!required&&s==""||System.Net.Mail.MailAddress.TryCreate(s,out var parsed)&&parsed.Address==s,"Enter a valid email address.");
    }
    void SaveAccount()=>Change(()=>{
        var first=Setup;
        Require(first||Admin,"Administrator access required.");
        account.Name=account.Name.Trim();account.Email=account.Email.Trim();
        Email(account.Email,true);
        Require(account.Name.Length>0&&!account.Name.Contains('@'),"Enter a username without @.");
        Require(!db.Users.Any(u=>u.Id!=account.Id&&(Same(u.Name,account.Name)||Same(u.Email,account.Email))),"Username or email already in use.");
        if(first){account.Role="Administrator";account.Active=true;}
        if(account.Id==me?.Id)Require(account.Active&&account.Role=="Administrator","Keep your own administrator account active.");
        if(pass!=""||account.Digest=="")account.Reset(pass);
        Replace(db.Users,account);
        if(first||me?.Id==account.Id)me=account;
        account=new();
    },"Account saved");
    void SaveCompany()=>Change(()=>{
        Require(Admin&&brand.Company.Trim()!="","Enter the business name.");
        Email(brand.Email);
        db.Company=brand.Company.Trim();db.ShortName=brand.ShortName.Trim();db.Contact=brand.Contact;db.Email=brand.Email;
        db.Phone=brand.Phone;db.Logo=brand.Logo;db.Terms=brand.Terms;db.Template=brand.Template;
    },"Company profile updated");
    void EditPerson(Person? p=null){
        person=p==null?new():Workspace.Copy(p);
        if(p==null&&page=="Employees"){int n=1;person.Number=db.NextNumber(ref n);}
        Open(page=="Employees"?"Employee":"Client");
    }
    void EditRate(Rate? r=null){
        revision=r?.Used==true||r?.Active==false;
        rate=r==null?new():Workspace.Copy(r);
        if(revision){rate.Id=Guid.NewGuid().ToString();rate.Used=false;}
        Open(revision?"New rate version":r==null?"New rate":"Edit rate");
    }
    void EditItem(Item? i=null){
        existing=i!=null;line=i==null?new():Workspace.Copy(i);
        Open(Job.Status!="Draft"?"Assign employees":existing?"Edit item":"Add item");
    }
    void PaymentForm(string kind){
        entry=new(){Kind=kind,Owner=id,Name=page=="Project"?Job.Name:Worker.Name,By=me!.Name};Open("Record "+kind.ToLowerInvariant());
    }
    void SaveDialog(){
        if(dialog=="User"){SaveAccount();return;}
        Change(()=>{
            switch(dialog){
                case "Client":case "Employee":
                    Require(person.Name.Trim()!="","Enter a name.");Email(person.Email);
                    if(dialog=="Employee")Require(person.Number.Trim()!=""&&!db.Staff.Any(s=>s.Id!=person.Id&&Same(s.Number,person.Number)),"Use a unique employee number.");
                    Replace(dialog=="Employee"?db.Staff:db.Clients,person);break;
                case "New project":
                    Require(draft.Name.Trim()!=""&&draft.Client!=""&&DateOnly.TryParse(draft.Date,out _),"Enter the project name, client and date.");
                    db.Projects.Add(draft);Navigate("Project",draft.Id);break;
                case "Estimate costs":
                    Require(new[]{draft.Materials,draft.Transport,draft.Installation,draft.Overhead,draft.Margin}.Min()>=0&&draft.Margin<100,"Use positive costs or zero and a margin below 100%.");
                    Replace(db.Projects,draft);break;
                case "Add item":case "Edit item":case "Assign employees":
                    editor!.Validate();
                    if(dialog!="Assign employees")line.By=me!.Name;
                    Replace(Job.Items,line);
                    var used=db.Rates.FirstOrDefault(r=>r.Id==line.Band.Id);
                    if(used!=null)used.Used=true;
                    break;
                case "Remove item":Job.Items.RemoveAll(x=>x.Id==line.Id);break;
                case "Cancel project":Job.Status="Cancelled";break;
                case "Disable rate":db.Rates.First(x=>x.Id==rate.Id).Active=false;break;
                case "New rate":case "Edit rate":case "New rate version":
                    rate.Code=rate.Code.Trim();rate.Family=rate.Family.Trim();
                    Require(revision||!db.Rates.Any(x=>x.Id!=rate.Id&&Same(x.Code,rate.Code)),"This class exists. Open the original rate to revise.");
                    db.PutRate(rate);break;
                case "Record payment":case "Record receipt":case "Record expense":
                    Require(entry.Amount>0&&entry.Note.Trim()!="","Enter an amount and reference.");
                    entry.Date=DateTime.Now.ToString("O");db.Payments.Add(entry);break;
                case "Complete fabrication":case "Complete spraying":
                    var fab=dialog=="Complete fabrication";
                    var task=Job.Items.First(i=>i.Id==line.Id);
                    task.Validate(fab);Require(task.Done(fab)==null&&Job.Status=="In progress","This service is unavailable.");
                    if(fab)task.FabricationDone=DateTime.Now.ToString("O");else task.SprayingDone=DateTime.Now.ToString("O");
                    break;
                default:throw new Exception("Unknown action.");
            }
        });
    }
    string Next=>Job.Status switch{"Draft"=>"Approved","Approved"=>"In progress","In progress"=>"Completed",_=>""};
    void Advance()=>Change(()=>{
        Require(Job.Items.Count>0,"Add an item first.");
        if(Next=="Completed")Require(Job.Items.All(i=>(i.Fabrication==0||i.FabricationDone!=null)&&(i.Spraying==0||i.SprayingDone!=null)),"Finish each service first.");
        Job.Status=Next;
    },"Project updated");
}
