using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class QueueWindow {
    bool placing;
    async Task Place(string name,string repository,int number,Label info){
        if(placing)return;
        if(gameDir==null || GameDirectory(gameDir)!=gameDir || LauncherBase(gameDir,installRoot)!=launcherRoot){info.Text="Recheck the installed game folder.";return;}
        string[] rows;
        using(var reader=new StreamReader(typeof(QueueWindow).Assembly.GetManifestResourceStream("releases.txt")))
            rows=reader.ReadToEnd().Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
        var record=rows[number].Split('|');
        var uri=new Uri(record[0]);
        if(!uri.AbsoluteUri.StartsWith("https://github.com/"+repository+"/releases/download/",StringComparison.Ordinal)){
            info.Text="Package reference mismatch.";return;
        }
        var folder=Path.Combine(launcherRoot,name);
        if(Directory.Exists(folder)){info.Text="Already present in "+folder;return;}
        var work=folder+".staging-"+Guid.NewGuid().ToString("N");
        placing=true;
        try{
            Directory.CreateDirectory(work);
            string file=Path.Combine(work,Path.GetFileName(uri.LocalPath));
            using(var client=new WebClient()){
                client.Headers["User-Agent"]="GrandTransferAuto/1.3";
                client.DownloadProgressChanged+=(s,e)=>info.Text="Downloading "+name+"    /    "+e.ProgressPercentage+"%";
                await client.DownloadFileTaskAsync(uri,file);
            }
            info.Text="Checking SHA-256 and preparing "+name;
            await Task.Run(()=>{
                using(var input=File.OpenRead(file))
                using(var hash=SHA256.Create()){
                    var actual=BitConverter.ToString(hash.ComputeHash(input)).Replace("-","");
                    if(!String.Equals(actual,record[1],StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Package checksum mismatch. Do not use the staging folder.");
                }
                if(file.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)){
                    string unpacked=Path.Combine(work,"portable");
                    ZipFile.ExtractToDirectory(file,unpacked);
                    Directory.Move(unpacked,folder);
                    File.Delete(file);
                    Directory.Delete(work);
                }else Directory.Move(work,folder);
            });
            info.Text="Saved to "+folder;
        }catch(Exception error){info.Text="Could not place "+name+". "+error.Message;}
        finally{placing=false;}
    }
}


