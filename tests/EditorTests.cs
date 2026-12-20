// Compile with Editor.cs and Snap.cs only. Exercise the real WinForms mouse
// handlers on a private test thread, with an in-memory set of HUD panels.
using System;
using System.Drawing;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class Hud {
    public int W=1024,H=768;
    public bool Inset=true;
    public System.Diagnostics.Process Game=System.Diagnostics.Process.GetCurrentProcess();
    public Dictionary<string,Point> Changes=new Dictionary<string,Point>();
    public sealed class Panel {
        public string Name;
        public int Side;
        public bool Party,Preview;
        public Rectangle Home;
        public Point Offset;
        public Rectangle Box { get { var box=Home;box.Offset(Offset);return box; } }
    }
    public List<Panel> Panels=new List<Panel>{
        new Panel{Name="Health + XP",Side=1,Home=new Rectangle(100,398,461,140)},
        new Panel{Name="Stats",Side=1,Home=new Rectangle(561,471,300,67)},
        new Panel{Name="Minimap",Side=-1,Home=new Rectangle(750,80,170,170)},
        new Panel{Name="Action bar",Side=0,Home=new Rectangle(100,566,800,152)}
    };
    public void Move(Panel panel,Point offset){panel.Offset=offset;}
    public Point PartyOffset;
    public void MoveParty(Point offset){PartyOffset=offset;}
    public void Refresh(){}
    public void Preset(bool inset,bool stack){throw new Exception("Unexpected preset");}
    public void Save(){throw new Exception("Unexpected save");}
}

class EditorTests {
    [DllImport("user32")]static extern bool SetKeyboardState(byte[] state);
    static void Mouse(Editor form,string action,int x,int y) {
        typeof(Editor).GetMethod("OnMouse"+action,BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(form,new object[]{new MouseEventArgs(MouseButtons.Left,1,x,y,0)});
    }
    [STAThread] static void Main(){
        var hud=new Hud();
        using(var form=new Editor(hud,new Rectangle(0,0,hud.W,hud.H),Keys.F8)){
            var state=new byte[256];
            Mouse(form,"Down",610,500);
            Mouse(form,"Move",616,493);
            if(hud.Panels[1].Offset!=new Point(6,-7))throw new Exception("Free drag failed");
            state[(int)Keys.ControlKey]=128;
            if(!SetKeyboardState(state))throw new Exception("Control state");
            Mouse(form,"Move",615,494);
            if(!hud.Panels[1].Offset.IsEmpty)throw new Exception("Snap failed");
            state[(int)Keys.ControlKey]=0;SetKeyboardState(state);
            Mouse(form,"Move",616,493);
            if(hud.Panels[1].Offset!=new Point(6,-7))throw new Exception("Release failed");
            state[(int)Keys.ControlKey]=128;SetKeyboardState(state);
            Mouse(form,"Up",616,493);
            if(!hud.Panels[1].Offset.IsEmpty)throw new Exception("Drop failed");
            state[(int)Keys.ControlKey]=0;SetKeyboardState(state);
            Console.WriteLine("Editor free drag, Ctrl alignment, release and drop passed.");
            var slot=new Hud.Panel{Name="Party 1",Party=true,Preview=true,Side=-1,Home=new Rectangle(620,80,100,150)};
            hud.Panels.Add(slot);
            Mouse(form,"Down",650,110);
            Mouse(form,"Up",630,130);
            if(slot.Offset!=new Point(-20,20))throw new Exception("Individual party drag");
            state[(int)Keys.ShiftKey]=128; SetKeyboardState(state);
            Mouse(form,"Down",650,110);
            Mouse(form,"Move",640,95);
            Mouse(form,"Up",630,90);
            if(hud.PartyOffset!=new Point(-20,-20) || slot.Offset!=new Point(-20,20) || !hud.Panels[2].Offset.IsEmpty)
                throw new Exception("Party drag should preserve individual deltas and minimap");
            state[(int)Keys.ShiftKey]=0; SetKeyboardState(state);
            Mouse(form,"Down",650,110);
            hud.Panels.Remove(slot);
            form.RefreshPanels();
            Mouse(form,"Up",670,130);
            if(slot.Offset!=new Point(-20,20))throw new Exception("Removed slot edited during drag");
            var subtitles=new Hud.Panel{Name="Subtitles",Side=0,Home=new Rectangle(270,260,510,70)};
            hud.Panels.Add(subtitles);
            state[(int)Keys.ShiftKey]=128; SetKeyboardState(state);
            Mouse(form,"Down",510,280);
            Mouse(form,"Up",530,230);
            state[(int)Keys.ShiftKey]=0; SetKeyboardState(state);
            if(subtitles.Offset!=new Point(20,-50) || !hud.Panels[3].Offset.IsEmpty)
                throw new Exception("Subtitles should move independently of the action bar");
            Console.WriteLine("Subtitle drag passed.");
            Console.WriteLine("Party slot, Shift group and disappearing handle passed.");
        }
    }
}
