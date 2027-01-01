using System.IO.Compression;
using System.Text.Json;
using System.Xml;
using Android.Print;
using Android.Webkit;
namespace DotForge;
public sealed class PhonePage:ContentPage
{
    protected override bool OnBackButtonPressed(){
        if(Content?.Handler?.PlatformView is Android.Webkit.WebView web){
            web.EvaluateJavascript("Boolean(window.workshopBack && window.workshopBack())",new BackResult());
            return true;
        }
        return base.OnBackButtonPressed();
    }
    sealed class BackResult : Java.Lang.Object,IValueCallback {
        public void OnReceiveValue(Java.Lang.Object? value){
            if(value?.ToString()!="true")Platform.CurrentActivity?.MoveTaskToBack(true);
        }
    }
}
public sealed partial class Storage
{
    public void SetCaption(string company,string user,bool dark){}
    public Task SharePdfAsync()=>MainThread.InvokeOnMainThreadAsync(()=>{
        var activity=Platform.CurrentActivity;
        if(View?.Handler?.PlatformView is not Android.Webkit.WebView web ||
            activity?.GetSystemService(Android.Content.Context.PrintService) is not PrintManager manager)
            throw new InvalidOperationException("Android printing is unavailable.");
        var name=$"PSForge-{DateTime.Now:yyyyMMdd-HHmmss}";
        manager.Print(name,web.CreatePrintDocumentAdapter(name),new PrintAttributes.Builder().Build());
    });
    // A small Open XML sheet avoids shipping desktop font and layout libraries.
    public string Excel(string json){
        var name=$"PSForge-{DateTime.Now:yyyyMMdd-HHmmss}.xlsx";
        var path=Path.Combine(FileSystem.CacheDirectory,name);
        using(var archive=ZipFile.Open(path,ZipArchiveMode.Create)){
            void Add(string file,string xml){
                using var writer=new StreamWriter(archive.CreateEntry(file).Open());
                writer.Write(xml);
            }
            Add("[Content_Types].xml","""
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>
                """);
            Add("_rels/.rels","""
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>
                """);
            Add("xl/workbook.xml","""
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Report" sheetId="1" r:id="rId1"/></sheets></workbook>
                """);
            Add("xl/_rels/workbook.xml.rels","""
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>
                """);
            using var stream=archive.CreateEntry("xl/worksheets/sheet1.xml").Open();
            using var xml=XmlWriter.Create(stream);
            const string ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            void Start(string element)=>xml.WriteStartElement(element,ns);
            Start("worksheet");Start("sheetData");
            using var document=JsonDocument.Parse(json);
            foreach(var row in document.RootElement.EnumerateArray()){
                Start("row");
                foreach(var v in row.EnumerateArray()){
                    Start("c");
                    if(v.ValueKind==JsonValueKind.Number)xml.WriteElementString("v",ns,v.GetRawText());
                    else{
                        xml.WriteAttributeString("t","inlineStr");
                        Start("is");xml.WriteElementString("t",ns,v.ToString());xml.WriteEndElement();
                    }
                    xml.WriteEndElement();
                }
                xml.WriteEndElement();
            }
            xml.WriteEndDocument();
        }
        MainThread.BeginInvokeOnMainThread(async()=>{
            try{await Microsoft.Maui.ApplicationModel.DataTransfer.Share.Default.RequestAsync(new ShareFileRequest{Title="Share workbook",File=new ShareFile(path)});}
            catch(Exception ex){if(View?.Window?.Page is Page p)await p.DisplayAlertAsync("Export",ex.Message,"Close");}
        });
        return name+" in temporary storage. Use Share to keep a copy.";
    }
}
