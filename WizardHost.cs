using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Host only the main window belonging to the exact process we launched.
sealed class WizardHost : IDisposable {
    [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr child,IntPtr parent);
    [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr w,out Rect rect);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr w,int field);
    [DllImport("user32.dll",SetLastError=true)] static extern int SetWindowLong(IntPtr w,int field,int style);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr w,IntPtr after,int x,int y,int width,int height,uint flags);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w,out int pid);
    [DllImport("user32.dll")] static extern IntPtr GetWindowDpiAwarenessContext(IntPtr w);
    [DllImport("user32.dll")] static extern bool AreDpiAwarenessContextsEqual(IntPtr a,IntPtr b);
    [StructLayout(LayoutKind.Sequential)] struct Rect {public int left,top,right,bottom;}
    readonly int pid;
    readonly Panel panel;
    IntPtr child;
    int oldStyle;
    Rect original;
    const int Style=-16, Child=0x40000000, Popup=unchecked((int)0x80000000);
    const uint PositionFlags=0x0020|0x0004|0x0010;
    public WizardHost(Panel container,int processId){panel=container;pid=processId;}
    bool Owned(IntPtr w){
        int id;
        return w!=IntPtr.Zero && IsWindow(w) && GetWindowThreadProcessId(w,out id)!=0 && id==pid;
    }
    public bool Attached {get{return Owned(child) && GetParent(child)==panel.Handle;}}
    public bool Attach(IntPtr w){
        if(!Owned(w) || !IsWindowVisible(w) || GetParent(w)!=IntPtr.Zero || Attached)return false;
        try{
            if(!AreDpiAwarenessContextsEqual(GetWindowDpiAwarenessContext(w),GetWindowDpiAwarenessContext(panel.Handle)))return false;
        }catch(EntryPointNotFoundException){return false;}
        if(!GetWindowRect(w,out original))return false;
        int width=original.right-original.left,height=original.bottom-original.top;
        if(width<200 || height<120 || width>panel.ClientSize.Width || height>panel.ClientSize.Height)return false;
        oldStyle=GetWindowLong(w,Style);
        if(oldStyle==0 || (oldStyle&Child)!=0 || SetWindowLong(w,Style,(oldStyle&~Popup)|Child)==0)return false;
        SetParent(w,panel.Handle);
        if(GetParent(w)!=panel.Handle){SetWindowLong(w,Style,oldStyle);return false;}
        child=w;
        if(SetWindowPos(w,IntPtr.Zero,(panel.ClientSize.Width-width)/2,(panel.ClientSize.Height-height)/2,width,height,PositionFlags))return true;
        Dispose();return false;
    }
    public void Dispose(){
        if(!Attached)return;
        SetParent(child,IntPtr.Zero);
        if(GetParent(child)==panel.Handle)return;
        SetWindowLong(child,Style,oldStyle);
        SetWindowPos(child,IntPtr.Zero,original.left,original.top,original.right-original.left,original.bottom-original.top,PositionFlags);
        child=IntPtr.Zero;
    }
}
