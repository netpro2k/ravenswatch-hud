using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace RavenswatchHUD {
    public static class Entry {
        static int started;
        public static int Start(string unused) {
            if(Interlocked.Exchange(ref started,1)!=0)return 0;
            var thread=new Thread(Run){IsBackground=true, Name="Ravenswatch HUD editor"};
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            return 0;
        }
        internal static void Log(string status) {
            try {
                var dir=Path.GetDirectoryName(typeof(Entry).Assembly.Location);
                File.WriteAllText(Path.Combine(dir,"HUD.log"),DateTime.Now.ToString("s")+" "+status+Environment.NewLine);
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        static void Run() {
            try {
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException,true);
                using(var game=Process.GetCurrentProcess())
                using(var app=new App(game))Application.Run(app);
            } catch(Exception e){Log(e.ToString());}
        }
    }
}

sealed class App : ApplicationContext {
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr w);
    [DllImport("user32")] static extern bool GetClientRect(IntPtr w,out Rectangle r);
    [DllImport("user32")] static extern bool ClientToScreen(IntPtr w,ref Point p);
    [DllImport("user32")] static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,int key);
    [DllImport("user32")] static extern bool UnregisterHotKey(IntPtr window,int id);
    readonly NotifyIcon tray;
    const Keys Shortcut=Keys.F8;
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=30};
    Hud hud;
    Editor editor;
    IntPtr gameWindow;
    int tick;
    readonly Process game;
    bool reported;
    bool registered;
    void EnableKey(bool active){
        if(registered==active)return;
        if(active)registered=RegisterHotKey(keys.Handle,88,0x4000,(int)Shortcut);
        else {UnregisterHotKey(keys.Handle,88);registered=false;}
    }
    sealed class KeyWindow : NativeWindow {
        public Action Toggle;
        public KeyWindow(){CreateHandle(new CreateParams());}
        protected override void WndProc(ref Message msg){
            if(msg.Msg==0x312 && msg.WParam.ToInt32()==88)Toggle();
            else base.WndProc(ref msg);
        }
    }
    readonly KeyWindow keys=new KeyWindow();
    internal App(Process child) {
        game=child;
        RavenswatchHUD.Entry.Log("Waiting for the Ravenswatch window.");
        keys.Toggle=()=>{
            if(editor!=null)editor.Finish();
            else if(gameWindow==GetForegroundWindow())Edit();
        };
        var menu=new ContextMenuStrip();
        menu.Items.Add("Edit layout   "+Shortcut,null,(s,e)=>Edit());
        menu.Items.Add("Restore HUD and disable editor",null,(s,e)=>ExitThread());
        tray=new NotifyIcon{Text="Ravenswatch HUD | Waiting for a run",Icon=new Icon(typeof(App),"Hud.ico"),
            ContextMenuStrip=menu,Visible=true};
        tray.DoubleClick+=(s,e)=>Edit();
        timer.Tick+=(s,e)=>Tick();timer.Start();
    }
    void Tick() {
        try {
            if(hud==null) {
                game.Refresh();
                gameWindow=game.MainWindowHandle;
                if(gameWindow==IntPtr.Zero)return;
                hud=new Hud(game);
                RavenswatchHUD.Entry.Log("Supported build. Waiting for the HUD.");
            }
            if(tick++%15==0){
                if(editor==null){
                    game.Refresh();
                    gameWindow=game.MainWindowHandle;
                }
                hud.Refresh();
                if(hud.Ready && !reported) {
                    reported=true;
                    RavenswatchHUD.Entry.Log("HUD ready at "+hud.W+"x"+hud.H+". Press "+Shortcut+" to edit.");
                }
                tray.Text=hud.Ready?"Ravenswatch HUD | "+Shortcut+" to edit":"Ravenswatch HUD | Waiting for a run";
                if(editor!=null){
                    if(!hud.Ready || editor.Width!=hud.W || editor.Height!=hud.H)editor.Close();
                    else editor.RefreshPanels();
                }
            }
            var foreground=GetForegroundWindow();
            EnableKey(hud.Ready && ((gameWindow!=IntPtr.Zero && gameWindow==foreground) ||
                (editor!=null && editor.Handle==foreground)));
        } catch(Exception ex){
            timer.Stop();RavenswatchHUD.Entry.Log(ex.ToString());ExitThread();
        }
    }
    void Edit() {
        if(editor!=null){editor.Activate();return;}
        if(hud==null || !hud.Ready){tray.ShowBalloonTip(3000,"Ravenswatch HUD","Press "+Shortcut+" once the HUD appears.",ToolTipIcon.Info);return;}
        Rectangle r; Point p=new Point();
        if(!GetClientRect(gameWindow,out r)||!ClientToScreen(gameWindow,ref p)||r.Size!=new Size(hud.W,hud.H)){
            tray.ShowBalloonTip(3000,"Ravenswatch HUD","Switch to borderless or windowed mode to edit.",ToolTipIcon.Info);return;
        }
        editor=new Editor(hud,new Rectangle(p,r.Size),Shortcut);
        editor.FormClosed+=(s,e)=>{editor=null;SetForegroundWindow(gameWindow);};
        editor.Show();SetForegroundWindow(editor.Handle);editor.Activate();
    }
    protected override void ExitThreadCore() {
        EnableKey(false);keys.DestroyHandle();
        timer.Stop();if(editor!=null)editor.Close();
        if(hud!=null)hud.Dispose();
        tray.Visible=false;tray.Dispose();timer.Dispose();base.ExitThreadCore();
    }
}
