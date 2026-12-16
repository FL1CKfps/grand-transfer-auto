using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class QueueWindow {
    bool verifying,installing;
    string setupDir,setupHash,gameDir,installRoot,launcherRoot;
    Label guide,spaceNote,installNote;
    Button cleanup,launch,locate,copyPath;
    TextBox destination;
    readonly Panel wizardPanel=new Panel();
    void InstallationPage(){
        setup.Visible=dash.Visible=view.Visible=false;
        if(!Controls.Contains(finish))Controls.Add(finish);
        finish.BringToFront();
        finish.Controls.Clear();
        extractionStatus=null;
        Text=title+"   /   Installation";
        AddText("01    ARCHIVES          /          02    INSTALLATION          /          03    LAUNCHERS",20,14,mint);
        guide=AddText("Prepare installation",49,29,Color.White);
        AddText("1    Check the extracted installer files",112,17,Color.White);
        installNote=AddText("Checking setup.exe and installation data…",140,15,muted);
        installNote.AutoSize=false;installNote.Size=new Size(690,49);
        extractionBar=new ProgressBar{Location=new Point(34,195),Size=new Size(690,12)};
        finish.Controls.Add(extractionBar);
        AddText("2    Copy this destination into Setup",231,17,Color.White);
        destination=new TextBox{Location=new Point(34,269),Width=510,Font=Face(17,false),
            BackColor=Color.FromArgb(35,35,53),ForeColor=Color.White,ReadOnly=true};
        finish.Controls.Add(destination);
        var baseDir=new DirectoryInfo(parts);
        if(baseDir.Name.Equals("Parts",StringComparison.OrdinalIgnoreCase) && baseDir.Parent!=null)baseDir=baseDir.Parent;
        installRoot=Path.Combine(baseDir.FullName,"Installed");
        destination.Text=installRoot;
        copyPath=ActionButton("Copy path",557,260,167);
        copyPath.Parent=finish;
        copyPath.Click+=delegate{CopyLocation(destination.Text);};
        spaceNote=AddText("",313,15,muted);
        spaceNote.AutoSize=false;spaceNote.Size=new Size(690,48);
        cleanup=ActionButton("Free archive space",34,370,277);
        launch=ActionButton("Review and launch Setup",325,370,399,true);
        locate=ActionButton("Already installed?   Select the game folder",34,435,690);
        foreach(var b in new[]{cleanup,launch,locate})b.Parent=finish;
        cleanup.Enabled=launch.Enabled=false;
        cleanup.Click+=delegate{CleanUpArchives(false);};
        launch.Click+=async delegate{await LaunchWizard();};
        locate.Click+=delegate{
            using(var picker=new FolderBrowserDialog{Description="Choose the installed folder or its game subfolder",SelectedPath=Directory.Exists(installRoot)?installRoot:Path.GetDirectoryName(installRoot)}){
                if(picker.ShowDialog(this)==DialogResult.OK)TryInstalled(picker.SelectedPath);
            }
        };
        AddText("3    Finish Setup and its file check. Launchers become available after detection.",503,15,muted);
        RefreshSpace();
    }
    void CopyLocation(string path){
        try{Clipboard.SetText(path);}catch(Exception){MessageBox.Show(path,"Copy this path");}
    }
    void RefreshSpace(){
        long free=new DriveInfo(Path.GetPathRoot(installRoot)).AvailableFreeSpace/GiB;
        spaceNote.Text=String.Format("{0} GiB free on {1}    /    Budget 209 GiB plus temporary space.\nSetup may also need temporary space on the system drive.",free,Path.GetPathRoot(installRoot));
        spaceNote.ForeColor=free>=209?muted:pink;
        launch.Enabled=setupHash!=null && free>=209 && !installing;
    }
    async Task PrepareInstallation(bool automaticCleanup){
        InstallationPage();
        setupHash=null;
        var remembered=Path.Combine(root,"installed.txt");
        if(!automaticCleanup && !busy && File.Exists(remembered)){
            var saved=File.ReadAllText(remembered);
            if(GameDirectory(saved)!=null && MessageBox.Show("Open launcher choices for "+saved+"?",title,MessageBoxButtons.YesNo)==DialogResult.Yes){
                TryInstalled(saved);return;
            }
        }
        verifying=true;
        locate.Enabled=false;
        try{
            setupDir=SetupDirectory(output);
            if(setupDir==null)throw new IOException("No unique setup.exe with fg-01.bin found. Keep the archives and check the extracted folder.");
            guide.Text="Verifying installation data";
            var report=new Progress<int>(p=>{
                if(!verifying)return;
                extractionBar.Value=p;
                installNote.Text="Checking data files    /    "+p+"%    /    Keep the window open.";
            });
            setupHash=await Task.Run(()=>CheckInstaller(setupDir,((IProgress<int>)report).Report));
            extractionBar.Value=100;
            guide.Text="Installer files ready";
            installNote.Text="Data checks passed. Setup still needs to install the game. Review its source before running it.";
            cleanup.Enabled=Directory.Exists(parts) && Missing(links,parts).Length==0;
            if(automaticCleanup && cleanup.Enabled)CleanUpArchives(true);
            RefreshSpace();
            SaveRecord("Awaiting installation");
        }catch(Exception ex){
            guide.Text="Check installation files";
            installNote.Text=ex.Message;
            SaveRecord("Check installation files");
        }finally{verifying=false;locate.Enabled=true;}
    }
    void CleanUpArchives(bool automatic){
        try{
            if(setupHash==null || !links.SequenceEqual(defaultLinks) || SetupDirectory(output)!=setupDir ||
                setupHash!=Digest(Path.Combine(setupDir,"setup.exe"),System.Security.Cryptography.SHA256.Create()))
                throw new IOException("Installer or queue changed. Cleanup disabled.");
            if(Directory.GetFiles(setupDir,"*.bin").Sum(p=>new FileInfo(p).Length)<130*GiB)
                throw new IOException("Unexpected data size. Keep the archives and check the output.");
            if(!automatic && MessageBox.Show("Permanently remove only the "+links.Length+" verified RAR volumes in "+parts+"? The extracted installer files will be kept.",title,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            RemoveVolumes(parts,links);
            cleanup.Enabled=false;
            installNote.Text="Archive space freed. The verified installer data remains in "+output;
            RefreshSpace();
        }catch(Exception ex){installNote.Text="Cleanup stopped. "+ex.Message;RefreshSpace();}
    }
    void TryInstalled(string folder){
        try{
            var found=GameDirectory(folder);
            if(found==null || Within(found,output))throw new IOException("Select the installed folder containing the game executable and MicrosoftGame.config.");
            var rootDir=new DirectoryInfo(found);
            var parent=rootDir.Name.Equals("game",StringComparison.OrdinalIgnoreCase)?rootDir.Parent:rootDir;
            if(parent==null)throw new IOException("Select a dedicated game directory.");
            launcherRoot=LauncherBase(found,parent.FullName);
            gameDir=found;installRoot=parent.FullName;
            File.WriteAllText(Path.Combine(root,"installed.txt"),gameDir);
            SaveRecord("Game folder detected");
            LauncherPage();
        }catch(Exception e){installNote.Text=e.Message;}
    }
    async Task LaunchWizard(){
        if(installing || setupHash==null)return;
        var exe=Path.Combine(setupDir,"setup.exe");
        try{
            RefreshSpace();
            if(!launch.Enabled)return;
            if(MessageBox.Show("Open this third-party program?\n\n"+exe+"\n\nSHA-256\n"+setupHash+
                "\n\nThe data checks do not verify the publisher or safety. Continue only if you trust this installer. Use the destination shown in the app.",title,
                MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            if(SetupDirectory(output)!=setupDir || setupHash!=Digest(exe,System.Security.Cryptography.SHA256.Create()))
                throw new IOException("The setup file changed. Recheck the extracted files.");
            // Preserve Windows Internet-zone checks for an extracted third-party installer.
            if(!File.Exists(exe+":Zone.Identifier")){
                using(var zone=new FileStream(exe+":Zone.Identifier",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
                    if(zone.Length==0){
                        byte[] marker=System.Text.Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n");
                        zone.Write(marker,0,marker.Length);
                    }
                }
            }
            installing=true;
            SaveRecord("Installing");
            using(var process=Process.Start(new ProcessStartInfo(exe){WorkingDirectory=setupDir,UseShellExecute=true,WindowStyle=ProcessWindowStyle.Normal})){
                if(process==null)throw new IOException("Check the separate Setup window. Select the installed game folder when finished.");
                int result=await MonitorWizard(process);
                if(result!=0){installNote.Text="Setup closed with code "+result+". Check the installer before continuing.";SaveRecord("Setup interrupted");return;}
            }
            SaveRecord("Awaiting game folder");TryInstalled(installRoot);
        }catch(Exception e){installNote.Text="Setup did not finish. "+e.Message;SaveRecord("Setup interrupted");}
        finally{installing=false;RefreshSpace();}
    }
    async Task<int> MonitorWizard(Process process){
        var oldSize=ClientSize;var oldLocation=Location;
        var bounds=Screen.FromControl(this).WorkingArea;
        var hostPage=new Panel{Dock=DockStyle.Fill};
        Controls.Add(hostPage);hostPage.BringToFront();
        ClientSize=new Size(Math.Min(1080,bounds.Width-24),Math.Min(810,bounds.Height-62));
        CenterToScreen();
        var note=AddText("Setup is running. Windows may show separate prompts.",16,16,mint);note.Parent=hostPage;
        var dest=AddText(installRoot,51,14,Color.White);dest.Parent=hostPage;
        var copy=ActionButton("Copy path",ClientSize.Width-273,22,118);copy.Parent=hostPage;
        copy.Click+=delegate{CopyLocation(installRoot);};
        var pop=ActionButton("Pop out",ClientSize.Width-145,22,118);pop.Parent=hostPage;pop.Enabled=false;
        wizardPanel.SetBounds(0,90,ClientSize.Width,ClientSize.Height-90);
        hostPage.Controls.Add(wizardPanel);
        using(var host=new WizardHost(wizardPanel,process.Id)){
            bool detached=false;
            pop.Click+=delegate{host.Dispose();detached=true;pop.Enabled=false;note.Text="Finish Setup in its separate window.";};
            try{
                while(!process.HasExited){
                    await Task.Delay(600);
                    if(process.HasExited)break;
                    if(!detached && !host.Attached){
                        process.Refresh();
                        if(host.Attach(process.MainWindowHandle)){
                            pop.Enabled=true;note.Text="Complete the installer below.";
                        }else note.Text="Waiting for Setup in its own window…";
                    }
                }
                return process.ExitCode;
            }finally{
                host.Dispose();hostPage.Controls.Remove(wizardPanel);hostPage.Dispose();
                ClientSize=oldSize;Location=oldLocation;
            }
        }
    }
}
