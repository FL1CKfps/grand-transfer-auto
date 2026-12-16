using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class QueueWindow {
    // Observe an older release without starting a second queue.
    async Task Follow(string folder,string log,bool reclaim){
        try{
            if(!links.SequenceEqual(defaultLinks) || !Directory.Exists(parts) || Directory.Exists(folder) ||
                !File.Exists(log) || !Within(folder,LocalPath(extracted.Text)) || !Within(log,Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)))
                throw new IOException("Expected a running transfer with a new extraction folder.");
            output=folder;
            long initial=new FileInfo(log).Length;
            setup.Visible=false;FinishPage();
            Text=title+"   /   Installation assistant";
            warning.Text="EXISTING TRANSFER    /    KEEP THE DOWNLOADER OPEN";
            phase.Text="Waiting for extraction";
            AddText("After extraction",180,22,System.Drawing.Color.White);
            var help=AddText("1    Verify the extracted data against its checksum list.\n\n2    "+
                (reclaim?"Remove only the 76 matching RARs from the archive drive.":"Keep the archives until you choose to remove them.")+
                "\n\n3    Review Setup and choose the game destination.\n\n4    Finish installation to unlock the launcher list.",230,16,muted);
            var toggle=ActionButton(reclaim?"Keep archives instead":"Free space after verification",34,455,320);
            toggle.Parent=finish;
            toggle.Click+=delegate{reclaim=!reclaim;toggle.Text=reclaim?"Keep archives instead":"Free space after verification";
                help.Text="1    Verify the extracted data against its checksum list.\n\n2    "+(reclaim?"Remove only the 76 matching RARs from the archive drive.":"Keep the archives until you choose to remove them.")+"\n\n3    Review Setup and choose the game destination.\n\n4    Finish installation to unlock the launcher list.";};
            int last=-1;
            while(!IsDisposed){
                int done=links.Length-Missing(links,parts).Length;
                if(done!=last){
                    last=done;
                    Text=title+"   /   Waiting for extraction ("+done+" of 76)";
                    File.AppendAllText(Path.Combine(root,"installation.log"),DateTime.Now+"    "+done+" of 76 volumes saved"+Environment.NewLine);
                }
                percent.Text=done+"/76";percent.Left=599;
                extractionBar.Value=done*100/76;
                extractionStatus.Text="Volumes saved. The original window shows live download and extraction progress.";
                if(done==76 && Directory.Exists(folder)){
                    using(var file=new FileStream(log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){
                        if(file.Length>=initial){
                            file.Position=initial;
                            using(var reader=new StreamReader(file)){
                                if(reader.ReadToEnd().Split('\n').Any(line=>line.TrimEnd().EndsWith("Complete. Extracted to "+folder,StringComparison.OrdinalIgnoreCase)))break;
                            }
                        }
                    }
                }
                await Task.Delay(10000);
            }
            if(!IsDisposed){
                File.AppendAllText(Path.Combine(root,"installation.log"),DateTime.Now+"    Extraction finished. Verifying data."+Environment.NewLine);
                await PrepareInstallation(reclaim);
                File.AppendAllText(Path.Combine(root,"installation.log"),DateTime.Now+"    "+installNote.Text+Environment.NewLine);
            }
        }catch(Exception e){if(!IsDisposed)MessageBox.Show(e.Message,title);}
    }
}
