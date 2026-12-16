using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using System.Security.Cryptography;

partial class QueueWindow {
    static void InstallTests(string folder,string[] files){
        var work=Path.Combine(folder,"installer-test");
        Directory.CreateDirectory(Path.Combine(work,"MD5"));
        File.Copy(Application.ExecutablePath,Path.Combine(work,"setup.exe"));
        string bin=Path.Combine(work,"fg-01.bin");
        File.WriteAllText(bin,"test");
        string checksum=Path.Combine(work,"MD5","fitgirl-bins.md5");
        File.WriteAllText(checksum,Digest(bin,MD5.Create())+" *fg-01.bin");
        if(SetupDirectory(work)!=work || CheckInstaller(work,p=>{}).Length!=64 || GameDirectory(work)!=null)
            throw new Exception("Installer detection failed");
        File.AppendAllText(bin,"bad");
        bool rejected=false;
        try{CheckInstaller(work,p=>{});}catch(InvalidDataException){rejected=true;}
        if(!rejected)throw new Exception("Damaged data accepted");
        string installed=Path.Combine(folder,"installed"),dir=Path.Combine(installed,"game");
        Directory.CreateDirectory(dir);
        File.Copy(Application.ExecutablePath,Path.Combine(dir,gameExe));
        if(GameDirectory(installed)!=null)throw new Exception("Incomplete game accepted");
        File.WriteAllText(Path.Combine(dir,"MicrosoftGame.config"),"<Game/>");
        if(GameDirectory(installed)!=dir || GameDirectory(dir)!=dir || Within(LauncherBase(dir,installed),installed))
            throw new Exception("Game folder check failed");
        var archives=Path.Combine(folder,"cleanup-test");
        Directory.CreateDirectory(archives);
        string[] pair={files[0],files[1]};
        string first=Path.Combine(archives,pair[0].Split('#')[1]);
        string last=Path.Combine(archives,pair[1].Split('#')[1]);
        string other=Path.Combine(archives,"unrelated.rar");
        File.WriteAllText(other,"leave");
        using(var f=File.Create(first)){f.Write(new byte[]{82,97,114,33,26,7,0,0},0,8);f.SetLength(volume);}
        totalParts=2;
        try{RemoveVolumes(archives,pair);throw new Exception("Missing archive accepted");}catch(IOException){}
        if(!File.Exists(first))throw new Exception("Partial deletion");
        using(var f=File.Create(last)){f.Write(new byte[]{82,97,114,33,26,7,0,0},0,8);f.SetLength(2000000);}
        RemoveVolumes(archives,pair);
        if(File.Exists(first)||File.Exists(last)||!File.Exists(other))throw new Exception("Cleanup test failed");
        totalParts=files.Length;
    }
    static void HostTest(){
        using(var window=new Form{Text="Installer frame test",ClientSize=new Size(700,500),Opacity=0}){
            var panel=new Panel{Dock=DockStyle.Fill};
            window.Controls.Add(panel);window.Show();Application.DoEvents();
            using(var child=Process.Start(Application.ExecutablePath,"--mock-window")){
                try{
                    for(int i=0;i<80 && child.MainWindowHandle==IntPtr.Zero;i++){Thread.Sleep(50);child.Refresh();Application.DoEvents();}
                    using(var host=new WizardHost(panel,child.Id)){
                        if(!host.Attach(child.MainWindowHandle) || !host.Attached)throw new Exception("Mock attach failed");
                        host.Dispose();
                        if(host.Attached)throw new Exception("Mock detach failed");
                    }
                    child.Refresh();child.CloseMainWindow();
                    if(!child.WaitForExit(4000) || child.ExitCode!=12)throw new Exception("Mock cancellation failed");
                }finally{if(!child.HasExited)child.CloseMainWindow();}
            }
        }
    }
    static void MockWindow(){
        using(var mock=new Form{Opacity=0.01,Text="Installer test fixture",ClientSize=new Size(340,200)}){
            var timeout=new System.Windows.Forms.Timer{Interval=12000};
            timeout.Tick+=delegate{mock.Close();};timeout.Start();
            Application.Run(mock);
            Environment.Exit(12);
        }
    }
}
