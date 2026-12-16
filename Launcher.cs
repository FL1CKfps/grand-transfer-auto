using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;

class Launcher {
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern bool SetDllDirectory(string dir);
    [STAThread] static int Main(string[] args){
        try{
            var assembly=Assembly.GetExecutingAssembly();
            var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GrandTransferAuto","runtime",assembly.ManifestModule.ModuleVersionId.ToString("N"));
            Directory.CreateDirectory(folder);
            foreach(var name in assembly.GetManifestResourceNames()){
                var file=Path.Combine(folder,name);
                if(File.Exists(file))continue;
                using(var stream=assembly.GetManifestResourceStream(name))
                using(var output=File.Open(file,FileMode.CreateNew))stream.CopyTo(output);
            }
            if(!SetDllDirectory(folder)) throw new Exception("Cannot load WebView2.");
            AppDomain.CurrentDomain.AssemblyResolve+=(sender,e)=>{
                var name=new AssemblyName(e.Name).Name;
                if(name!="Microsoft.Web.WebView2.Core" && name!="Microsoft.Web.WebView2.WinForms")return null;
                return Assembly.LoadFrom(Path.Combine(folder,name+".dll"));
            };
            QueueWindow.Launch(args);
            return 0;
        }catch(Exception error){
            if(args.Length>0)File.WriteAllText("failure.log",error.ToString());
            else MessageBox.Show(error.Message,"Grand Transfer Auto");
            return 1;
        }
    }
}
