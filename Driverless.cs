using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
namespace AC8MouseFlight {
    // Foreground only. The keyboard filter is installed only for an armed flight.
    // No game memory access, system settings, persistence or input logging.
    public sealed class Bridge : IDisposable {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w,out int pid);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr w,int msg,IntPtr wp,IntPtr lp);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string mod);
        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id,Filter fn,IntPtr mod,int thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h,int code,IntPtr wp,IntPtr lp);
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint v,uint kind);
        [DllImport("user32.dll")] static extern uint SendInput(uint n,Keyboard[] items,int size);
        [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(Device[] dev,uint n,uint sz);
        [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr l,uint cmd,ref Raw r,ref uint size,uint hdr);
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
        [StructLayout(LayoutKind.Sequential)] struct Device {public ushort page,usage; public uint flags; public IntPtr hwnd;}
        // x64 RAWINPUT, header=24 bytes; only the relative mouse deltas are read.
        [StructLayout(LayoutKind.Explicit,Size=48)] struct Raw {
            [FieldOffset(0)]public uint type;
            [FieldOffset(24)]public ushort flags;
            [FieldOffset(36)]public int dx;
            [FieldOffset(40)]public int dy;
        }
        [StructLayout(LayoutKind.Explicit,Size=40)] struct Keyboard {
            [FieldOffset(0)]public uint type;
            [FieldOffset(10)]public ushort scan;
            [FieldOffset(12)]public uint flags;
        }
        delegate IntPtr Filter(int code,IntPtr wp,IntPtr lp);
        public const int Wake=0x8001;
        readonly Filter filter;
        readonly IntPtr window;
        IntPtr bound,hook;
        bool f8,cancel,resolution,raw;
        volatile bool running;
        int enqueued,mask;
        readonly Keyboard[] changes=new Keyboard[16];
        public readonly Mixer Control=new Mixer();
        readonly Stopwatch clock=Stopwatch.StartNew();
        double last;
        Profile map;
        System.Threading.Timer timer;
        public bool Armed {get{return running;}}
        public string Notice="";
        public Bridge(IntPtr window) { this.window=window; filter=Key; }
        public static bool Held(int key) {return key!=0&&(GetAsyncKeyState(key)&0x8000)!=0;}
        static bool IsGame(IntPtr w) {
            if(w==IntPtr.Zero)return false;
            int pid;
            GetWindowThreadProcessId(w,out pid);
            try {
                using(Process p=Process.GetProcessById(pid)) {
                    return p.ProcessName.Equals("AceCombat8",StringComparison.OrdinalIgnoreCase)&&
                      p.MainWindowHandle==w&&p.MainWindowTitle.StartsWith("ACE COMBAT 8",StringComparison.OrdinalIgnoreCase);
                }
            } catch {return false;}
        }
        bool Mouse(bool enable) {
            Device d=new Device{page=1,usage=2,flags=enable?0x100u:1u,hwnd=enable?window:IntPtr.Zero};
            return RegisterRawInputDevices(new Device[]{d},1,(uint)Marshal.SizeOf(d));
        }
        public void OnInput(IntPtr lp) {
            if(!running||cancel||GetForegroundWindow()!=bound||Looking())return;
            Raw data=new Raw();uint size=48;
            if(GetRawInputData(lp,0x10000003,ref data,ref size,24)==48&&data.type==0&&(data.flags&1)==0)
                Control.Jet.Feed(data.dx,data.dy);
        }
        bool Looking(){return Held(map.Look)||Held(map.Look2);}
        bool Routed(int v) {
            return (Control.Layout&&Mixer.IsLayout(v))||Array.IndexOf(map.Action,v)>=0;
        }
        IntPtr Key(int code,IntPtr wp,IntPtr lp) {
            if(code>=0&&running&&!cancel&&GetForegroundWindow()==bound&&(Marshal.ReadInt32(lp,8)&16)==0){
                int v=Marshal.ReadInt32(lp);
                bool down=(wp.ToInt64()==0x100||wp.ToInt64()==0x104);
                if(down&&(v==27||v==13||v==9||v==91||v==92||v==164||v==165||v==119)){
                    if(v==119)f8=true;
                    cancel=true;
                    PostMessage(window,Wake,IntPtr.Zero,IntPtr.Zero);
                } else if(Routed(v)){
                    Control.Set(v,down);
                    return new IntPtr(1);
                }
            }
            return CallNextHookEx(hook,code,wp,lp);
        }
        // F8 is only polled. Nothing is registered globally in standby.
        public void Poll() {
            bool v=Held(119);
            bool edge=v&&!f8;f8=v;
            if(running) {
                if(edge||cancel||GetForegroundWindow()!=bound)Stop("已断开，按 F8 可重新接入");
            }else if(edge){
                IntPtr w=GetForegroundWindow();
                if(!IsGame(w))return;
                map=Profile.Load();
                string why=map.Check(Control.Layout);
                if(why!=""){Notice=why;System.Media.SystemSounds.Exclamation.Play();return;}
                for(int k=32;k<164;k++)if(Routed(k)&&Held(k)){Notice="请松开飞行按键，再按 F8";return;}
                if(Held(164)||Held(165)||Held(91)||Held(92)||GetForegroundWindow()!=w)return;
                bound=w; Control.Reset();cancel=false;
                raw=Mouse(true);
                if(raw)hook=SetWindowsHookEx(13,filter,GetModuleHandle(null),0);
                if(!raw||hook==IntPtr.Zero){Stop("系统未能接入输入设备");return;}
                resolution=timeBeginPeriod(1)==0;
                running=true;last=clock.Elapsed.TotalSeconds;
                timer=new System.Threading.Timer(delegate(object sender){
                    if(running&&Interlocked.Exchange(ref enqueued,1)==0)
                        PostMessage(window,Wake,IntPtr.Zero,IntPtr.Zero);
                },null,0,3);
                Notice="飞控已接入";
                System.Media.SystemSounds.Asterisk.Play();
            }
        }
        bool Emit(int next) {
            int n=0;
            // Release old directions first, then apply the new directions as one batch.
            for(int pass=0;pass<2;pass++){
                int diff=pass==0?mask&~next:next&~mask;
                for(int i=0;i<8;i++) if((diff&(1<<i))!=0){
                    int vk=map.Action[i];
                    uint scan=MapVirtualKey((uint)vk,4);
                    if(scan==0)return false;
                    changes[n++]=new Keyboard{type=1,scan=(ushort)(scan&255),
                        flags=(uint)(8|(pass==0?2:0)|((scan&0xff00)==0xe000?1:0))};
                }
            }
            if(n==0)return true;
            if(next!=0&&(cancel||GetForegroundWindow()!=bound))return false;
            if(SendInput((uint)n,changes,40)!=(uint)n){ mask|=next;return false; }
            mask=next;
            return true;
        }
        public void Tick() {
            Interlocked.Exchange(ref enqueued,0);
            if(!running)return;
            if(cancel||GetForegroundWindow()!=bound){Stop("已断开，按 F8 可重新接入");return;}
            double now=clock.Elapsed.TotalSeconds;
            if(now-last>.100){Stop("定时器超时，飞控已暂停");return;}
            bool look=Looking();
            if(now-last<1.0/120)return;
            while(now-last>=1.0/120){ Control.Tick(map,look);last+=1.0/120; }
            if(!Emit(Control.Mask()))Stop("系统未接受输入，已暂停");
        }
        public void Stop(string note) {
            bool was=running; running=false;
            if(timer!=null){timer.Dispose();timer=null;}
            if(hook!=IntPtr.Zero){UnhookWindowsHookEx(hook);hook=IntPtr.Zero;}
            if(raw){Mouse(false);raw=false;}
            if(resolution){timeEndPeriod(1);resolution=false;}
            if(mask!=0){Emit(0);mask=0;}
            bound=IntPtr.Zero;
            Control.Reset();
            Notice=note;
            if(was)System.Media.SystemSounds.Beep.Play();
        }
        public void Dispose(){Stop("");}
    }
}
