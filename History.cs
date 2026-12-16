using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Security.Cryptography;

partial class QueueWindow {
    public class Job {
        public int Schema=1;
        public string Name,ArchiveFolder,OutputFolder,State,UpdatedUtc,CreatedUtc;
        public string[] Links;
        public int[] Completed;
        public int CurrentPart,ExtractionPercent;
        public long SavedBytes,ExpectedBytes;
        public override string ToString(){
            return String.Format("{0}    /    {1} of {2}    /    {3}",Name,Completed.Length,Links.Length,State);
        }
    }
    static string historyPath=Path.Combine(root,"History");
    Job job;
    string recordFile;
    DateTime checkpoint;

    void BeginRecord(){
        var identity=String.Join("\n",links)+"\n"+parts.ToUpperInvariant()+"\n"+output.ToUpperInvariant();
        using(var hash=SHA256.Create()){
            var key=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(identity))).Replace("-","");
            recordFile=Path.Combine(historyPath,key+".json");
        }
        string created=DateTime.UtcNow.ToString("o");
        if(File.Exists(recordFile)){
            try{created=ReadRecord(recordFile).CreatedUtc;}catch(Exception){}
        }
        job=new Job {Name=links.SequenceEqual(defaultLinks)?"Default queue":links[0].Split('#')[1].Substring(0,links[0].Split('#')[1].Length-11),
            Links=links,ArchiveFolder=parts,OutputFolder=output,CreatedUtc=created};
        var missing=Missing(links,parts);
        for(int i=0;i<links.Length;i++)finished[i]=!missing.Contains(i);
        if(missing.Length>0){
            index=missing[0];expected=volume;
            var file=FindPartial(Path.Combine(parts,links[index].Split('#')[1]));
            if(File.Exists(file)){
                using(var input=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))received=input.Length;
            }
        }
        SaveRecord("Ready");
    }

    void SaveRecord(string state,bool throttle=false){
        if(job==null || (throttle && DateTime.UtcNow<checkpoint))return;
        checkpoint=DateTime.UtcNow.AddSeconds(5);
        try{
            job.Completed=Enumerable.Range(1,job.Links.Length).Where(i=>finished[i-1]).ToArray();
            job.CurrentPart=Enumerable.Range(1,job.Links.Length).FirstOrDefault(i=>!finished[i-1]);
            job.SavedBytes=job.CurrentPart==index+1?System.Threading.Interlocked.Read(ref received):0;
            job.ExpectedBytes=job.CurrentPart==index+1?System.Threading.Interlocked.Read(ref expected):0;
            job.State=state;
            job.ExtractionPercent=extractionBar==null?0:extractionBar.Value;
            job.UpdatedUtc=DateTime.UtcNow.ToString("o");
            Directory.CreateDirectory(historyPath);
            string temp=recordFile+".tmp";
            File.WriteAllText(temp,new JavaScriptSerializer().Serialize(job));
            if(File.Exists(recordFile))File.Replace(temp,recordFile,null);
            else File.Move(temp,recordFile);
        }catch(Exception){Text=title+"  /  History could not be saved";}
    }
    static Job ReadRecord(string path){
        return new JavaScriptSerializer().Deserialize<Job>(File.ReadAllText(path));
    }
    void History(Label label){
        using(var dialog=new Form{Text="Local download history",StartPosition=FormStartPosition.CenterParent,
            ClientSize=new Size(680,390),BackColor=BackColor,ForeColor=Color.White,Font=Font,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
            var list=new ListBox{Left=18,Top=18,Width=644,Height=155,BackColor=Color.FromArgb(35,35,53),
                ForeColor=Color.White,HorizontalScrollbar=true,BorderStyle=BorderStyle.None};
            var details=new Label{Left=18,Top=182,Width=644,Height=140,Text="No saved transfers on this PC yet."};
            var restore=new Button{Text="Load selected queue",Left=18,Top=330,Height=42,Width=644,BackColor=pink,ForeColor=BackColor,FlatStyle=FlatStyle.Flat,Enabled=false};
            dialog.Controls.AddRange(new Control[]{list,details,restore});
            list.SelectedIndexChanged+=delegate{
                var item=list.SelectedItem as Job;
                if(item==null)return;
                restore.Enabled=true;
                details.Text=String.Format("Saved {0:u}    /    Extraction {1}%\n{2}\nArchives   {3}\nOutput   {4}",
                    DateTime.Parse(item.UpdatedUtc).ToUniversalTime(),item.ExtractionPercent,
                    item.CurrentPart==0?"All parts saved":"Part "+item.CurrentPart+"    /    "+item.SavedBytes.ToString("N0")+" bytes saved",
                    item.ArchiveFolder,item.OutputFolder);
            };
            if(Directory.Exists(historyPath)){
                foreach(var file in Directory.GetFiles(historyPath,"*.json").OrderByDescending(File.GetLastWriteTimeUtc)){
                    try{
                        var j=ReadRecord(file);
                        DateTime updated;
                        if(j!=null && j.Links!=null && j.Links.SequenceEqual(defaultLinks))j.Name="Default queue";
                        if(j!=null && j.Schema==1 && j.Completed!=null && j.Links!=null && j.Links.Length>=2 && DateTime.TryParse(j.UpdatedUtc,out updated))list.Items.Add(j);
                    }catch(Exception){}
                }
            }
            if(list.Items.Count>0)list.SelectedIndex=0;
            restore.Click+=delegate{
                try{
                    var item=(Job)list.SelectedItem;
                    var imported=ValidateList(item.Links);
                    var a=LocalPath(item.ArchiveFolder);
                    var b=LocalPath(Path.GetDirectoryName(item.OutputFolder));
                    links=imported;
                    archives.Text=a;extracted.Text=b;
                    File.WriteAllLines(listFile,links);
                    File.WriteAllLines(settings,new[]{a,b});
                    label.Text=totalParts+" links restored";
                    CheckLocations();dialog.Close();
                }catch(Exception error){MessageBox.Show(error.Message);}
            };
            dialog.ShowDialog(this);
        }
    }
}
