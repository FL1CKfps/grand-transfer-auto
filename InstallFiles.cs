using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

partial class QueueWindow {
    const string gameExe="game_scarlett_master.exe";
    static bool Plain(string path){
        return (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;
    }
    static bool HasHeader(string path){
        if(!File.Exists(path) || !Plain(path))return false;
        using(var f=File.OpenRead(path))return f.Length>1024 && f.ReadByte()==77 && f.ReadByte()==90;
    }
    static string GameDirectory(string path){
        foreach(var dir in new[]{Path.Combine(path,"game"),path}){
            if(Directory.Exists(dir) && Plain(dir) && HasHeader(Path.Combine(dir,gameExe)) &&
                File.Exists(Path.Combine(dir,"MicrosoftGame.config")))return dir;
        }
        return null;
    }
    static string SetupDirectory(string output){
        if(!Directory.Exists(output) || !Plain(output))return null;
        var matches=new[]{output}.Concat(Directory.GetDirectories(output)).Where(d=>Plain(d) &&
            HasHeader(Path.Combine(d,"setup.exe")) && File.Exists(Path.Combine(d,"fg-01.bin"))).ToArray();
        return matches.Length==1?matches[0]:null;
    }
    static string Digest(string file,HashAlgorithm alg){
        using(alg)using(var stream=File.OpenRead(file))
            return BitConverter.ToString(alg.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
    }
    // Check consistency against the extracted data manifest. This does not establish publisher trust.
    static string CheckInstaller(string dir,Action<int> report){
        string manifest=Path.Combine(dir,"MD5","fitgirl-bins.md5");
        if(!File.Exists(manifest) || !Plain(Path.GetDirectoryName(manifest)) || !Plain(manifest))
            throw new InvalidDataException("Missing data checksum list. Archives kept.");
        var hashes=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var line in File.ReadLines(manifest)){
            var match=Regex.Match(line.Trim(),@"^([a-fA-F0-9]{32})\s+\*?(?:(?:\.\.|\.)[\\/])?([^\\/:]+\.bin)$",RegexOptions.IgnoreCase);
            if(match.Success)hashes.Add(match.Groups[2].Value,match.Groups[1].Value);
        }
        string[] bins=Directory.GetFiles(dir,"*.bin");
        if(!hashes.ContainsKey("fg-01.bin") || hashes.Count!=bins.Length ||
            bins.Any(p=>!Plain(p) || !hashes.ContainsKey(Path.GetFileName(p))))
            throw new InvalidDataException("Data files do not match the checksum list. Archives kept.");
        long total=bins.Sum(p=>new FileInfo(p).Length),read=0;
        if(total==0)throw new InvalidDataException("Empty data files.");
        var buffer=new byte[2*1024*1024];
        int last=-1;
        foreach(string file in bins){
            using(var hash=MD5.Create())
            using(var input=File.OpenRead(file)){
                int n;
                while((n=input.Read(buffer,0,buffer.Length))>0){
                    hash.TransformBlock(buffer,0,n,buffer,0);
                    read+=n;
                    int now=(int)(read*100/total);
                    if(now!=last){last=now;report(now);}
                }
                hash.TransformFinalBlock(buffer,0,0);
                if(!String.Equals(BitConverter.ToString(hash.Hash).Replace("-",""),hashes[Path.GetFileName(file)],StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(Path.GetFileName(file)+" failed its checksum. Archives kept.");
            }
        }
        return Digest(Path.Combine(dir,"setup.exe"),SHA256.Create());
    }
    static string[] ArchiveSet(string path,string[] list){
        if(!Plain(path))throw new IOException("Archive folder is a link.");
        var files=list.Select(link=>Path.Combine(path,link.Split('#')[1])).ToArray();
        for(int i=0;i<files.Length;i++){
            if(!File.Exists(files[i]) || !Plain(files[i]) || !Saved(files[i],i))
                throw new IOException("Missing or unexpected archive at part "+(i+1)+". No cleanup started.");
        }
        return files;
    }
    static void RemoveVolumes(string path,string[] list){
        var files=ArchiveSet(path,list);
        foreach(string file in files)File.Delete(file);
    }
    static string LauncherBase(string gameDir,string installRoot){
        var parent=Directory.GetParent(installRoot);
        if(parent==null)throw new IOException("Choose a dedicated installation folder.");
        string folder=Path.Combine(parent.FullName,"Community Launchers");
        if(Within(folder,gameDir)||Within(gameDir,folder)||Within(folder,installRoot)||
            (Directory.Exists(folder) && !Plain(folder)))throw new IOException("Launcher location overlaps the installation or is a link.");
        return folder;
    }
    static bool Within(string path,string parent){
        return (Path.GetFullPath(path).TrimEnd('\\')+"\\").StartsWith(Path.GetFullPath(parent).TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);
    }
}
