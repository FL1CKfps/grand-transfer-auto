using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

partial class QueueWindow : Form {
    const string rar = @"C:\Program Files\WinRAR\UnRAR.exe";
    const long GiB = 1073741824;
    readonly WebView2 view = new WebView2 { Dock = DockStyle.Fill };
    readonly Label banner = new Label { Dock = DockStyle.Top, Height = 80, Padding = new Padding(10) };
    string[] links;
    int index;

    string target,partial;
    static string FindPartial(string target){
        var preferred=target+".transfer-partial";
        if(File.Exists(preferred))return preferred;
        var existing=Directory.GetFiles(Path.GetDirectoryName(target),Path.GetFileName(target)+".*-partial")
            .Where(path=>File.Exists(path+".etag") && (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0).ToArray();
        if(existing.Length>1)throw new IOException("Multiple partial files found. Keep only one pair here.");
        return existing.Length==1?existing[0]:preferred;
    }
    bool requested;
    static int totalParts=76;
    static string listFile=Path.Combine(root,"parts.txt");
    static string[] Manifest(string path){
        var lines=File.ReadAllLines(path).Select(x=>x.Trim()).Where(x=>x.Length>0).ToArray();
        return ValidateList(lines);
    }
    static string[] ValidateList(string[] lines){
        if(lines.Length<2 || lines.Length>99)throw new Exception("Choose a list of 2 to 99 parts.");
        string stem=null;
        for(int i=0;i<lines.Length;i++){
            var match=Regex.Match(lines[i],@"^https://fuckingfast\.co/[a-z0-9]{12}#([a-zA-Z0-9_-][a-zA-Z0-9_. -]{0,84})\.part(\d{2})\.rar$");
            if(!match.Success || int.Parse(match.Groups[2].Value)!=i+1 || (stem!=null && match.Groups[1].Value!=stem))
                throw new Exception("Expected matching archive names and ordered links. Check row "+(i+1)+".");
            stem=match.Groups[1].Value;
        }
        totalParts=lines.Length;
        return lines;
    }
    const long volume=2097152000L;
    static bool Saved(string path,int i){
        if(!IsRar(path))return false;
        long size=new FileInfo(path).Length;
        return i==totalParts-1 ? size>1048576 && size<=volume : size==volume;
    }
    static int[] Missing(string[] files,string directory){
        return Enumerable.Range(0,totalParts).Where(i=>!Saved(Path.Combine(directory,files[i].Split('#')[1]),i)).ToArray();
    }
    static bool IsRar(string file) {
        if(!File.Exists(file)) return false;
        using(var f=File.OpenRead(file))return IsRarStream(f);
    }
    static void Extract(string first,string output,Action<int> report) {
        if(Directory.Exists(output)) throw new Exception("Destination already exists: "+output);
        string temp=output+".working-"+Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(temp);
        var info=new ProcessStartInfo(rar,"x -o- -p- -idc \""+first+"\" \""+temp+@"\\""") {
            CreateNoWindow=true, UseShellExecute=false, RedirectStandardOutput=true, RedirectStandardError=true };
        using(var process=Process.Start(info)){
            var errors=process.StandardError.ReadToEndAsync();
            // UnRAR redraws percentages with backspaces, often without a newline.
            int number=0,digits=0,last=-1;
            var buffer=new char[1024];
            int n;
            while((n=process.StandardOutput.Read(buffer,0,buffer.Length))>0){
                for(int i=0;i<n;i++){
                    char c=buffer[i];
                    if(c>='0' && c<='9'){
                        if(digits++<3)number=10*number+(c-'0');
                        continue;
                    }
                    if(c=='%' && digits>0 && digits<=3 && number<=100 && number>last){
                        last=number;report(number);
                    }
                    number=digits=0;
                }
            }
            process.WaitForExit();
            if(process.ExitCode!=0) throw new Exception("UnRAR exit "+process.ExitCode+" "+errors.Result);
        }
        Directory.Move(temp,output);
    }
    [STAThread] public static void Launch(string[] args) {
#if TESTS
        if(args.Length==1 && args[0]=="--mock-window"){MockWindow();return;}
        if(args.Length==2 && args[0]=="--test"){
            root=Path.GetDirectoryName(args[1]);listFile=Path.Combine(root,"parts.txt");settings=Path.Combine(root,"locations.txt");historyPath=Path.Combine(root,"History");
            if(ValidateList(defaultLinks).Length!=76 || defaultLinks.Distinct().Count()!=76)throw new Exception("Default queue failed");
            var files=Manifest(Path.Combine(Path.GetDirectoryName(args[1]),"parts.txt"));
            string folder=Path.GetDirectoryName(args[1]);
            var testPath=Path.Combine(folder,"old.rar");
            File.WriteAllText(testPath+".legacy-partial","test");
            File.WriteAllText(testPath+".legacy-partial.etag","test");
            if(FindPartial(testPath)!=testPath+".legacy-partial")throw new Exception("Partial detection failed");
            int[] missing=Missing(files,folder);
            if(!missing.SequenceEqual(Enumerable.Range(50,26))) throw new Exception("Resume test failed");
            if(!IsRar(args[1])) throw new Exception("Invalid RAR");
            var seen=new System.Collections.Generic.List<int>();
            Extract(args[1],Path.GetFullPath("test-output"),seen.Add);
            File.WriteAllText("progress-test.txt",String.Join(",",seen));
            if(!seen.Any(p=>p>0 && p<100) || !seen.Contains(100))throw new Exception("Progress test failed");
            var sample=new QueueWindow();
            sample.links=files;sample.parts=folder;sample.output=Path.Combine(folder,"Extracted");
            sample.BeginRecord();sample.received=123456;sample.SaveRecord("Paused");
            var saved=ReadRecord(sample.recordFile);
            if(saved.CurrentPart!=51 || saved.SavedBytes!=123456 || saved.Completed.Length!=50 || ValidateList(saved.Links).Length!=76)throw new Exception("History test failed");
            InstallTests(folder,files);
            HostTest();
            return;
        }
#endif
        bool created;
        bool follow=args.Length==4 && args[0]=="--follow";
        using(var gate=new System.Threading.Mutex(true,follow?"Local\\GrandTransferInstall":"Local\\GrandTransferDashboard",out created)){
            if(!created && !(args.Length==1 && (args[0]=="--preview" || args[0]=="--snapshot"))){MessageBox.Show("Grand Transfer Auto is already open.");return;}
            Directory.CreateDirectory(root);
            Application.EnableVisualStyles();
            try {
                var app=new QueueWindow();
                if(follow)app.Shown+=async delegate{await app.Follow(args[1],args[2],args[3]=="--reclaim");};
                if(args.Length==1 && args[0]=="--snapshot"){app.BeginRecord();app.SaveRecord("Imported");return;}
                if(args.Length==1 && args[0]=="--demo")app.Demo();
                if(args.Length==1 && args[0]=="--preview"){
                    app.links=ValidateList(defaultLinks);app.archives.Text=@"E:\Archives\Parts";
                    app.extracted.Text=@"D:\Games";
                    using(var bitmap=new System.Drawing.Bitmap(760,554)){
                        app.capacity.Text="Sample queue    /    Choose an archive folder and extraction destination.";app.capacity.ForeColor=app.muted;app.start.Enabled=false;
                        app.Opacity=0; app.Show(); app.start.Focus(); Application.DoEvents();
                        app.setup.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,760,554));
                        bitmap.Save("preview.png");
                        app.Demo();Application.DoEvents();app.dash.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,760,554));bitmap.Save("dashboard.png");
                        app.extracting=true;app.FinishPage();app.ShowExtraction(43);Application.DoEvents();app.finish.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,760,554));bitmap.Save("extraction.png");
                        app.extracting=false;app.InstallationPage();app.guide.Text="Installer files ready";app.installNote.Text="Data checks passed. Review the installer before launching.";app.extractionBar.Value=100;app.cleanup.Enabled=true;app.launch.Enabled=true;
                        app.spaceNote.Text="Allow 209 GiB plus temporary space. Setup may also need space on the system drive.";
                        app.finish.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,760,554));bitmap.Save("installation.png");
                        app.gameDir=@"E:\Archives\Installed\game";app.LauncherPage();app.finish.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,760,554));bitmap.Save("launchers.png");
                    }
                    return;
                }

                if(args.Length==1 && args[0]=="--resume" && File.Exists(settings))
                    app.Shown+=delegate{app.start.PerformClick();};
                Application.Run(app);
            }catch(Exception ex){
                MessageBox.Show(ex.Message,title);
            }
        }
    }
    void Status(string s){
        if(links!=null && links.SequenceEqual(defaultLinks)){
            s=Regex.Replace(s,@"https?://\S+","the host");
            foreach(var link in links)s=s.Replace(link.Split('#')[1],"archive volume");
        }
        message=s;dash.Invalidate();
        if(extractionStatus!=null)extractionStatus.Text=s;
        File.AppendAllText(Path.Combine(root,"progress.log"),DateTime.Now+" "+s+Environment.NewLine);
    }
    static bool Allowed(string url){
        Uri u;
        return Uri.TryCreate(url,UriKind.Absolute,out u) && u.Scheme=="https" &&
            (u.Host=="fuckingfast.co" || u.Host.EndsWith(".fuckingfast.co"));
    }
    async void Run(object sender,EventArgs args){
        try{
            BeginRecord();
            if(!File.Exists(rar)) throw new Exception("Install WinRAR in Program Files and restart.");
            if(Missing(links,parts).Length>0){
                Status("Connecting to the download host…");
                var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(root,"Browser"));
                await view.EnsureCoreWebView2Async(env);
                var web=view.CoreWebView2;
                web.Settings.AreDefaultScriptDialogsEnabled=false;
                web.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
                web.NavigationStarting+=(s,e)=>{if(!Allowed(e.Uri)) e.Cancel=true;};
                web.NewWindowRequested+=(s,e)=>{
                    e.Handled=true;
                    if(Allowed(e.Uri) && e.Uri.Contains("/dl/") && address==null) {
                        string url=e.Uri;
                        BeginInvoke(new Action(()=>web.Navigate(url)));
                    }
                };
                web.DownloadStarting+=(s,e)=>{
                    var op=e.DownloadOperation;
                    if(address!=null || target==null || !Allowed(op.Uri) ||
                       !String.Equals(Path.GetFileName(e.ResultFilePath),Path.GetFileName(target),StringComparison.OrdinalIgnoreCase)){
                        e.Cancel=true; return;
                    }
                    e.Cancel=true; e.Handled=true; address=op.Uri;
                };
                int[] missing=Missing(links,parts);
                int done=totalParts-missing.Length;
                for(int n=0;n<totalParts;n++)finished[n]=!missing.Contains(n);
                foreach(int number in missing){
                    index=number;
                    count=done;fraction=0;received=0;expected=volume;rate=0;remaining="Estimating";
                    target=Path.Combine(parts,links[index].Split('#')[1]);
                    partial=FindPartial(target);
                    string label="Part "+(index+1)+" / "+totalParts;
                    if(File.Exists(target)) throw new Exception("Incomplete archive. Move this file away and restart: "+Path.GetFileName(target));
                    CheckSpace(parts,output,totalParts-done);
                    for(int attempt=1;attempt<=4;attempt++){
                        address=null; requested=false;
                        if(Saved(partial,index) && (index<totalParts-1 || (File.Exists(partial+".length") && File.ReadAllText(partial+".length")==new FileInfo(partial).Length.ToString()))){
                            File.Move(partial,target);finished[index]=true;done++;break;
                        }
                        Status("Preparing the next download…");
                        web.Navigate(links[index]);
                        for(int tick=0;address==null && tick<180;tick++){
                            await Task.Delay(1000);
                            if(tick==14){verify.Visible=true;verify.BringToFront();Status("Waiting for host verification. Select Verify to open the host page.");}
                            if(address!=null || web.Source.Split('#')[0]!=links[index].Split('#')[0]) continue;
                            if(!requested){
                                var answer=await web.ExecuteScriptAsync(@"(()=>{
                                  const link=Array.from(document.scripts).map(s=>s.textContent.match(/https:\/\/(?:[\w-]+\.)*fuckingfast\.co\/dl\/[^'""\s)]+/)).find(Boolean);
                                  if(link){location.assign(link[0]);return true}
                                  const b=[...document.querySelectorAll('a,button')].find(x=>/^download(?: file)?$/i.test(x.innerText.trim())&&!x.disabled&&x.offsetWidth);
                                  if(b){b.click();return true}return false})()");
                                requested=answer=="true";
                            }

                        }
                        verify.Visible=false;view.Visible=false;verify.Text="Verify";
                        if(address==null) throw new Exception(label+" did not start. Check the host page and reopen the queue.");
                        try{
                            await Transfer(label,done);
                            if(stopping)return;
                            if(!Saved(partial,index))throw new InvalidDataException("Invalid RAR volume.");
                            File.Move(partial,target);
                            File.Delete(partial+".etag");File.Delete(partial+".length");
                            finished[index]=true;done++; SaveRecord("Downloading"); Status(label+" saved");break;
                        }catch(InvalidDataException){throw;}
                        catch(Exception error){
                            pause.Enabled=false;
                            if(attempt==4)throw;
                            Status(label+" retrying: "+error.Message);
                        }
                        await Task.Delay(5000*attempt);
                    }
                }
            }
            target=null;
            count=totalParts;fraction=1;rate=0;remaining="0m";for(int n=0;n<totalParts;n++)finished[n]=true;
            extracting=true;FinishPage();SaveRecord("Extracting");
            view.Visible=false;
            CheckSpace(parts,output,0);
            Status("UnRAR is extracting and checking your files.");
            var reporting=new Progress<int>(ShowExtraction);
            await Task.Run(()=>Extract(Path.Combine(parts,links[0].Split('#')[1]),output,((IProgress<int>)reporting).Report));
            FinishExtraction(true);SaveRecord("Extracted");
            Status("Complete. Extracted to "+output);
            if(links.SequenceEqual(defaultLinks))await PrepareInstallation(false);
        }catch(Exception ex){

            view.Visible=false;
            if(extracting)FinishExtraction(false);
            verify.Visible=false;
            SaveRecord("Stopped");Status("Stopped: "+ex.Message);
        }finally{if(stopping)SaveRecord("Stopped");busy=false;extracting=false;pause.Enabled=false;if(stopping)Close();}
    }
}




