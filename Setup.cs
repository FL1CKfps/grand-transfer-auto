using System;
using Microsoft.Web.WebView2.Core;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using System.Linq;

partial class QueueWindow {
    const string title="Grand Transfer Auto";
    static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GrandTransferAuto");
    static string settings=Path.Combine(root,"locations.txt");
    readonly Panel setup=new Panel { Dock=DockStyle.Fill };
    readonly Color pink=Color.FromArgb(255,141,177), muted=Color.FromArgb(185,186,209);
    TextBox archives, extracted;
    Label capacity;
    Button start, pause;
    bool busy, extracting;
    string parts,output;
    static Font Face(float size,bool bold){
        return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
    }
    Label Caption(string value,int y,int size,Color color,bool bold=false){
        var c=new Label {Text=value,Font=Face(size,bold),ForeColor=color,AutoSize=true,Location=new Point(34,y),BackColor=Color.Transparent};
        setup.Controls.Add(c);
        return c;
    }
    Button ActionButton(string text,int x,int y,int w,bool primary=false){
        var b=new Button {Text=text,Location=new Point(x,y),Size=new Size(w,42),FlatStyle=FlatStyle.Flat,
            Font=Face(15,true),Cursor=Cursors.Hand,BackColor=primary?pink:Color.FromArgb(53,52,77),
            ForeColor=primary?BackColor:Color.White};
        b.FlatAppearance.BorderSize=0;
        setup.Controls.Add(b);
        return b;
    }
    TextBox LocationRow(string label,int y,string path){
        Caption(label,y,15,Color.White,true);
        var box=new TextBox {Text=path,Location=new Point(46,y+36),Width=530,Font=Face(16,false),
            BorderStyle=BorderStyle.None,BackColor=Color.FromArgb(35,35,53),ForeColor=Color.White};
        setup.Controls.Add(box);
        var b=ActionButton("Browse...",600,y+25,124);
        b.Click+=delegate{
            using(var picker=new FolderBrowserDialog {Description=label,SelectedPath=box.Text}){
                if(picker.ShowDialog(this)==DialogResult.OK) box.Text=picker.SelectedPath;
            }
        };
        box.TextChanged+=delegate{CheckLocations();};
        return box;
    }
    static string LocalPath(string input){
        if(!System.Text.RegularExpressions.Regex.IsMatch(input,@"^[a-zA-Z]:\\")) throw new Exception("Choose a local drive for each folder.");
        var path=Path.GetFullPath(input);
        if(path.Length>137) throw new Exception("Choose a shorter folder path.");
        return path;
    }
    static void CheckSpace(string a,string b,int remaining){
        var source=new DriveInfo(Path.GetPathRoot(a));
        var dest=new DriveInfo(Path.GetPathRoot(b));
        long need=remaining==0?0:remaining*2L+3;
        long reserve=totalParts*2L+13;
        bool same=String.Equals(source.Name,dest.Name,StringComparison.OrdinalIgnoreCase);
        if(dest.AvailableFreeSpace<(reserve+(same?need:0))*GiB || source.AvailableFreeSpace<need*GiB)
            throw new Exception("Low disk space. Allow "+need+" GiB for parts and "+reserve+" GiB for extraction.");
    }
    void CheckLocations(){
        try{
            parts=LocalPath(archives.Text.Trim());
            output=Path.Combine(LocalPath(extracted.Text.Trim()),"Extracted");
            if(Directory.Exists(output)||File.Exists(output)) throw new Exception("Extracted already exists. Choose a different destination.");
            if(parts.StartsWith(output+"\\",StringComparison.OrdinalIgnoreCase)) throw new Exception("Keep archives outside the extracted folder.");
            if(links==null || links.Length==0)throw new Exception("Import a text file containing your archive links.");
            string nested=Path.Combine(parts,"Parts");
            if(links.Length>0 && Directory.Exists(nested) && Missing(links,nested).Length<totalParts)
                throw new Exception("Found existing volumes in Parts. Select that subfolder to resume.");
            int left=Missing(links,parts).Length;
            CheckSpace(parts,output,left);
            capacity.Text=String.Format("{0} of "+totalParts+" saved    /    {1} GiB free for archives    /    {2} GiB free at destination",
                totalParts-left,new DriveInfo(Path.GetPathRoot(parts)).AvailableFreeSpace/GiB,
                new DriveInfo(Path.GetPathRoot(output)).AvailableFreeSpace/GiB);
            capacity.ForeColor=Color.FromArgb(117,230,205);
            start.Enabled=true;
        }catch(Exception ex){capacity.Text=ex.Message;capacity.ForeColor=pink;start.Enabled=false;}
    }
    void Skyline(object sender,PaintEventArgs e){
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var area=new Rectangle(0,0,760,158);
        using(var sky=new LinearGradientBrush(area,Color.FromArgb(47,29,85),Color.FromArgb(173,62,123),0f))
            g.FillRectangle(sky,area);
        using(var sun=new LinearGradientBrush(area,Color.FromArgb(255,224,138),pink,90f)){
            g.FillEllipse(sun,531,10,158,158);
        }
        using(var ink=new SolidBrush(BackColor)){
            var rnd=new Random(6);
            for(int x=426;x<760;x+=18){
                int h=rnd.Next(17,67);
                g.FillRectangle(ink,x,158-h,18,h+10);
                for(int j=0;j<h-12;j+=9) if(rnd.Next(3)==1)g.FillRectangle(Brushes.Salmon,x+4,165-h+j,5,2);
            }
            g.FillRectangle(ink,34,156,726,16);
        }
        using(var field=new SolidBrush(archives.BackColor))
            foreach(int y in new[]{234,321}) g.FillRectangle(field,34,y,552,42);
    }
    public QueueWindow(){
        Text=title;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=Color.FromArgb(19,19,33);
        ForeColor=Color.White;
        Font=Face(15,false);
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        ClientSize=new Size(760,554);
        StartPosition=FormStartPosition.CenterScreen;
        InitDashboard();
        Controls.Add(setup);setup.BringToFront();
        setup.Paint+=Skyline;
        using(var stream=typeof(QueueWindow).Assembly.GetManifestResourceStream("app.ico"))
        using(var mark=new Icon(stream,96,96)){
            setup.Controls.Add(new PictureBox{Image=mark.ToBitmap(),BackColor=Color.Transparent,
                Location=new Point(32,34),Size=new Size(88,88),SizeMode=PictureBoxSizeMode.Zoom});
        }
        Caption(title,40,32,Color.White,true).Left=134;
        Caption("RAR downloader   /   Windows x64",90,15,Color.White).Left=136;
        var listLabel=Caption("76 parts ready",174,15,muted);
        var defaults=ActionButton("Default queue",248,162,173);
        defaults.Click+=delegate{
            links=ValidateList(defaultLinks);File.WriteAllLines(listFile,links);
            listLabel.Text="76 parts ready";CheckLocations();
        };
        var historyButton=ActionButton("History",433,162,120);
        historyButton.Click+=delegate{History(listLabel);};
        var import=ActionButton("Import links",565,162,159);
        import.Click+=delegate{
            using(var dialog=new OpenFileDialog{Filter="Text files (*.txt)|*.txt"}){
                if(dialog.ShowDialog()!=DialogResult.OK)return;
                try{
                    links=Manifest(dialog.FileName);
                    File.WriteAllLines(listFile,links);
                    listLabel.Text=links.SequenceEqual(defaultLinks)?"76 parts ready":totalParts+" links imported";
                    CheckLocations();
                }catch(Exception ex){MessageBox.Show(ex.Message);}
            }
        };
        string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","Archives");
        var paths=File.Exists(settings)?File.ReadAllLines(settings):new string[0];
        archives=LocationRow("Save archives in",209,paths.Length==2?paths[0]:Path.Combine(home,"Parts"));
        extracted=LocationRow("Extract into a new Extracted folder under",296,paths.Length==2?paths[1]:home);
        capacity=Caption("",378,14,muted);
        capacity.MaximumSize=new Size(690,40);
        Caption("For 2,000 MiB volumes. Requires WinRAR and Edge WebView2.",420,14,muted);
        var existing=ActionButton("Continue installation",34,454,255);
        existing.Click+=async delegate{
            try{
                parts=LocalPath(archives.Text.Trim());
                output=Path.Combine(LocalPath(extracted.Text.Trim()),"Extracted");
                if(!Directory.Exists(output)){
                    using(var picker=new FolderBrowserDialog{Description="Select the extracted installer folder, or cancel to locate an installed game.",SelectedPath=Path.GetDirectoryName(output)}){
                        if(picker.ShowDialog(this)==DialogResult.OK)output=picker.SelectedPath;
                    }
                }
                await PrepareInstallation(false);
            }catch(Exception ex){MessageBox.Show(ex.Message);}
        };
        start=ActionButton("Start transfer    →",303,454,421,true);
        start.Click+=delegate{
            CheckLocations();
            if(!start.Enabled)return;
            try{
                if(System.Diagnostics.Process.GetProcessesByName("Queue").Length>0 ||
                   System.Diagnostics.Process.GetProcessesByName("GrandTransferAuto").Any(p=>p.Id!=System.Diagnostics.Process.GetCurrentProcess().Id)){
                    MessageBox.Show("Another queue is open. Close the earlier app before starting a transfer.");return;
                }
                Directory.CreateDirectory(parts);
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllLines(settings,new[]{parts,Path.GetDirectoryName(output)});
                setup.Visible=false; dash.Visible=true; busy=true; Run(this,EventArgs.Empty);
            }catch(Exception error){MessageBox.Show(error.Message);}
        };
        Caption("Unofficial utility    /    Only download files you have permission to use.",515,13,muted);
        Caption("Built with ChatGPT",515,13,pink).Left=610;
        links=ValidateList(defaultLinks);
        if(File.Exists(listFile)){
            try{links=Manifest(listFile);listLabel.Text=links.SequenceEqual(defaultLinks)?"76 parts ready":totalParts+" links imported";}
            catch(Exception){links=new string[0];listLabel.Text="Invalid list"; }
        }
        var nested=Path.Combine(archives.Text,"Parts");
        if(links.Length>0 && Directory.Exists(nested) && Missing(links,nested).Length<totalParts)archives.Text=nested;
        CheckLocations();
        FormClosing+=delegate(object s,FormClosingEventArgs e){
            if(installing || verifying){MessageBox.Show("Wait for verification or Setup to finish before closing.");e.Cancel=true;}
            else if(placing){MessageBox.Show("Please wait for the launcher download to finish.");e.Cancel=true;}
            else if(extracting){MessageBox.Show("Extraction is in progress. Please wait.");e.Cancel=true;}
            else if(busy){
                e.Cancel=MessageBox.Show("Stop the queue? Saved bytes will be kept.",title,MessageBoxButtons.YesNo)!=DialogResult.Yes;
                if(!e.Cancel)SaveRecord("Stopped");
                if(!e.Cancel && current!=null){
                    e.Cancel=true;stopping=true;var req=current;if(req!=null)req.Abort();
                }
            }
        };
    }
}


