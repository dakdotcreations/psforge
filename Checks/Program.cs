using Workshop;
using static Workshop.Account;
void Reject(Action action){
    try{action();}catch(InvalidOperationException){return;}
    throw new Exception("Invalid value accepted.");
}
var w=Workspace.Read("""{"rev":5,"company":"DotForge","staff":[{"id":"A","name":"Test"}],"rates":[{"id":"R","code":"X","family":"Doors"}],"projects":[{"items":[{"band":{"id":"R"},"fabrication":99}]}]}""");
Require(w.Rev==5&&w.Company==""&&w.Staff[0].Number=="EMP-001"&&w.Rates[0].Used,"migration");
Reject(()=>w.PutRate(w.Rates[0]));
var r=new Rate{Code="X",Family="Doors",LowH=3,HighH=2,HighL=6,Fabrication=6000,Spraying=4000};
Reject(()=>w.PutRate(r));r.LowH=1;r.HighH=3;w.PutRate(r);
Require(!w.Rates[0].Active&&r.Active&&w.Projects[0].Quote()==99,"versioning");
var i=new Item{Family="Doors",Height=2.45m,Length=4.2m,Unit="Square metre"};
Reject(()=>i.Price(r,true,true,7000,null));
i.Price(r,true,true,null,null);Require(i.Fabrication+i.Spraying==102900,"area");
i.Unit="Metre";i.Price(r,false,true,null,null);Require(i.Spraying==16800&&i.Fabrication==0,"length");
i.Unit="Piece";i.Reason="Special";i.Price(r,true,false,7001,null);
i.FabricationShares.Add(new(){Id="A"});i.Divide(true);Require(i.FabricationShares[0].Amount==7001,"solo");
i.FabricationShares.Add(new(){Id="B"});i.Divide(true);i.Validate(true);
Require(i.FabricationShares[0].Amount==3501,"remainder");
w.Projects[0].Items.Add(i);Require(w.Balance(w.Staff[0])==0,"pending");
i.FabricationDone="2027-01-01";Require(w.Balance(w.Staff[0])==3501,"earned");
w.Payments.Add(new(){Kind="Expense",Owner="P",Amount=1000});
Require(w.Paid("P")==0&&w.Spent("P")==1000,"expenses");
var copy=Workspace.Copy(w);Require(copy.Projects[0].Items.Count==2,"round trip");
Console.WriteLine("Workshop checks passed");
var legacy=new Account{Id="legacy-login"};
Require(legacy.Hash("demo-pass-01")=="Spilya93Kfy1axgfeOwSK9LL1++Fzk3rOUwRxuFAaqs=","legacy password compatibility");
legacy.Reset("new-password");
Require(legacy.Hash("new-password")==legacy.Digest,"password reset");
i.Height=7;Reject(()=>i.Price(r,true,false,null,null));
var invoice=new Project{Materials=900,Margin=10};
Require(invoice.Quote()==1000,"margin");
Console.WriteLine("Account, range and quotation checks passed");
