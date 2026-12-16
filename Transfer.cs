using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class QueueWindow {
    volatile bool paused, stopping;
    volatile HttpWebRequest current;
    long received, expected;
    string address;

    void TogglePause(){
        paused=!paused;dash.Invalidate();SaveRecord(paused?"Paused":"Downloading");
        pause.Text=paused?"Resume":"Pause";
        var req=current;
        if(paused && req!=null) req.Abort();
    }

    // Keep a durable byte offset in the file itself. Never append an HTTP 200.
    void Fetch(string url,string agent,string page,string file,int number){
        string tagFile=file+".etag";
        using(var sink=new FileStream(file,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.Read,65536)){
            long offset=sink.Length;
            if(offset>0 && !IsRarStream(sink))throw new InvalidDataException("Invalid partial RAR. Move it out of the parts folder.");
            sink.Position=offset;
            string tag=File.Exists(tagFile)?File.ReadAllText(tagFile):"";
            if(offset>0 && !Regex.IsMatch(tag,"^\"[a-zA-Z0-9._:-]+\"$"))
                throw new InvalidDataException("Missing file identifier. Keep this partial separate and retry in a new folder.");
            var req=(HttpWebRequest)WebRequest.Create(url);
            current=req;
            req.UserAgent=agent;
            req.Referer=page;
            req.AllowAutoRedirect=false;
            req.Timeout=30000;
            req.ReadWriteTimeout=30000;
            if(offset>0){
                req.AddRange(offset);
                req.Headers["If-Range"]=tag;
            }
            if(paused || stopping)return;
            using(var res=(HttpWebResponse)req.GetResponse()){
                long length=res.ContentLength;
                long total=offset+length;
                if(offset>0){
                    if(res.StatusCode!=HttpStatusCode.PartialContent ||
                       res.Headers["Content-Range"]!="bytes "+offset+"-"+(total-1)+"/"+total ||
                       res.Headers["ETag"]!=tag)
                        throw new InvalidDataException("Host did not confirm the saved offset and file ID. Partial kept.");
                }else{
                    if(res.StatusCode!=HttpStatusCode.OK) throw new IOException("Unexpected download response.");
                    File.WriteAllText(tagFile,res.Headers["ETag"]??"");
                }
                if(length<=0 || (number<totalParts-1?total!=volume:total<=1048576 || total>volume))
                    throw new InvalidDataException("Unexpected file size. The host may have changed the archive.");
                File.WriteAllText(file+".length",total.ToString());
                System.Threading.Interlocked.Exchange(ref expected,total);
                using(var input=res.GetResponseStream()){
                    byte[] block=new byte[131072];
                    while(sink.Position<total && !paused && !stopping){
                        int n=input.Read(block,0,block.Length);
                        if(n==0) throw new IOException("Connection interrupted.");
                        sink.Write(block,0,n);
                        System.Threading.Interlocked.Exchange(ref received,sink.Position);
                    }
                    sink.Flush(true);
                }
            }
        }
    }
    static bool IsRarStream(Stream f){
        byte[] h=new byte[8];
        return f.Read(h,0,8)==8 && BitConverter.ToString(h).StartsWith("52-61-72-21-1A-07-");
    }

    async Task Transfer(string label,int done){
        string file=partial;
        var agent=view.CoreWebView2.Settings.UserAgent;
        var page=links[index].Split('#')[0];
        pause.Enabled=true;
        do {
            while(paused && !stopping){dash.Invalidate();await Task.Delay(200);}
            if(stopping)return;
            received=File.Exists(file)?new FileInfo(file).Length:0;
            expected=volume;
            long previous=received;
            Status(label+"    /    "+(received>0?"Resuming from "+received/1048576+" MiB":"Downloading")+"    /    Automatic extraction enabled");
            var clock=Stopwatch.StartNew();
            double speed=0;
            var task=Task.Run(()=>Fetch(address,agent,page,file,index));
            while(!task.IsCompleted){
                await Task.WhenAny(task,Task.Delay(750));
                long bytes=System.Threading.Interlocked.Read(ref received);
                long total=System.Threading.Interlocked.Read(ref expected);
                fraction=Math.Min(1.0,(double)bytes/total);
                double sample=Math.Max(0,bytes-previous)/Math.Max(.01,clock.Elapsed.TotalSeconds);
                previous=bytes;clock.Restart();
                speed=speed==0?sample:.7*speed+.3*sample;
                double seconds=(total-bytes+(totalParts-1-done)*(double)volume)/Math.Max(1,speed);
                var t=TimeSpan.FromSeconds(Math.Max(0,Math.Min(864000,seconds)));
                remaining=seconds>0 && seconds<864000 ? ((int)t.TotalHours+"h "+t.Minutes+"m "+t.Seconds+"s") : "Estimating";
                rate=speed/1048576;Points(rate);SaveRecord(paused?"Paused":"Downloading",true);
            }
            try{await task;}
            catch(Exception){if(!paused && !stopping)throw;}
            finally{current=null;}
        }while(!stopping && (paused || received<expected));
        pause.Enabled=false;
    }
}


