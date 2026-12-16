using System;
using System.Drawing;
using System.Windows.Forms;

partial class QueueWindow {
    Label extractionStatus;
    readonly Panel finish=new Panel{Dock=DockStyle.Fill};
    Label phase, percent,warning;
    ProgressBar extractionBar;
    void ShowExtraction(int value){
        if(!extracting)return;
        extractionBar.Value=Math.Min(99,Math.Max(extractionBar.Value,value));
        SaveRecord("Extracting",true);
        percent.Text=extractionBar.Value+"%";
        Text=title+"   /   Extracting "+percent.Text;
        if(value>=100) phase.Text="Verifying archives";
    }
    void FinishExtraction(bool success){
        extracting=false;
        phase.Text=success?"Extraction complete":"Extraction stopped";
        warning.Text=success?"ALL FILES EXTRACTED    /    SAFE TO CLOSE":"EXTRACTION FAILED    /    CHECK THE ERROR BELOW";
        warning.ForeColor=success?mint:pink;
        if(success){extractionBar.Value=100;percent.Text="100%";}
        Text=title+"   /   "+phase.Text;
    }
    void FinishPage(){
        dash.Visible=view.Visible=false;
        Controls.Add(finish);
        finish.BringToFront();
        warning=AddText("KEEP THIS WINDOW OPEN    /    "+totalParts+" OF "+totalParts+" PARTS DOWNLOADED",16,14,pink);
        warning.Font=Face(14,true);
        phase=AddText("Extracting archives",39,28,Color.White);
        percent=AddText("0%",39,28,mint);percent.Left=628;
        extractionBar=new ProgressBar{Location=new Point(34,84),Size=new Size(690,16),Maximum=100};
        finish.Controls.Add(extractionBar);
        extractionStatus=AddText("UnRAR is extracting and checking your files.",109,15,muted);
        extractionStatus.AutoSize=false;extractionStatus.Size=new Size(694,44);
        AddText("Community launchers",157,21,Color.White);
        AddText("Select a portable package to download and verify it in a separate folder.",190,15,muted);
        string[,] apps={
            {"Americas Launcher","isaac-btw/AmericasLauncher"},
            {"VILauncher","dazacode/vilauncher"},
            {"ViceLauncher","LuckyHead11/ViceLauncher"},
            {"Classy","Keel62155/Classy"},
            {"Ignition","femurfracture/Ignition"},
            {"Leila","tshadofr/Leila"},
            {"Launcher do Rafa","RParagon/Launcher-do-rafa"},
            {"Larp Launcher","kadiratesdev/larp-launcher"},
            {"VODKA","skuza-oss/vodka"},
            {"XSEmu","zortos293/XSEmu"}
        };
        var info=AddText("Choose the installed game folder when your launcher asks for it.",469,15,mint);
        info.AutoSize=false;info.Size=new Size(696,42);
        int[] order={8,9,0,1,2,3,4,5,6,7};
        for(int row=0;row<order.Length;row++){
            int i=order[row];
            var b=ActionButton("   "+apps[i,0]+"    ↓",34+352*(row%2),219+49*(row/2),338);
            b.TextAlign=ContentAlignment.MiddleLeft;
            b.Parent=finish;
            int slot=i;
            b.Click+=async delegate{await Place(apps[slot,0],apps[slot,1],slot,info);};
        }
        AddText("Third-party releases   /   SHA-256 checked   /   Compatibility and safety unverified",514,14,muted);
    }
    Label AddText(string line,int y,int size,Color fg){
        var item=Caption(line,y,size,fg,size>15);
        item.Parent=finish;
        return item;
    }
}


