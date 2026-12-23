using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace AC8MouseFlight {
    // Signed axes: +X roll right, +Y pitch up. One step is 1/120 s.
    public sealed class Jet {
        const double dt=1.0/120;
        static readonly double frac=1-Math.Exp(-16*dt);
        double x,y;
        public double X,Y;
        public int Sensitivity=100;
        public bool Invert=false;
        public void Reset() { X=Y=x=y=0; }
        public void Feed(int dx,int dy) {
            x+=Math.Max(-190, Math.Min(190,dx));
            y+=Math.Max(-190, Math.Min(190,dy))*(Invert?-1:1);
        }
        public static double Clip(double v) { return Math.Max(-1,Math.Min(1,v)); }
        public void Tick() {
            double gain=Sensitivity*.000027;
            double sx=x*frac,sy=y*frac; x-=sx; y-=sy;
            X=Clip(sx/dt*gain/2.8);
            Y=Clip(sy/dt*gain/1.4);
        }
    }

    // Approximate the stick area with short key presses. Never queue the excess
    // of a saturated flick. Aim for two ticks per pulse unless direction changes.
    public sealed class Pulse {
        double debt;
        int sign,hold;
        public void Reset() { debt=0; sign=hold=0; }
        public int Tick(double v) {
            int dir=Math.Sign(v);
            double mag=Math.Abs(v);
            if(dir!=sign) {
                // Keep at most half a tick of error across a reversal, never the
                // previous direction itself. Reduces drift on fine corrections.
                debt=-Math.Min(.5,Math.Max(-.5,debt));
                hold=0; sign=dir;
            }
            if(hold>0) { --hold;debt+=mag-1;return sign; }
            if(mag<.001) { Reset();return 0; }
            debt+=mag;
            // Credit only a fraction of the known tail to avoid a delayed first tick.
            if(debt+Math.Min(.84,mag*3.5)>=1) {
                debt-=1; hold=1;
                return dir;
            }
            return 0;
        }
    }

    public sealed class Profile {
        public static readonly string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
          @"BANDAI NAMCO Entertainment\ACE COMBAT 8\Saved\SaveGames\System.sav");
        public const int Left=0,Right=1,Down=2,Up=3,YawL=4,YawR=5,Power=6,Brake=7;
        public static readonly string[] Fields={"RollLeftKey","RollRightKey","PitchDownKey","PitchUpKey","YawLeftKey","YawRightKey","ThrottleUpKey","ThrottleDownKey"};
        public readonly int[] Action=new int[8];
        public int Look,Look2;
        public bool Mouse,Camera,Expert;
        public string Error="";
        static int VKey(string name) {
            if(name=="SpaceBar")return 32;
            if(name=="LeftShift")return 160;
            if(name=="RightShift")return 161;
            if(name=="LeftControl")return 162;
            if(name=="RightControl")return 163;
            if(name=="LeftMouseButton")return 1;
            if(name=="RightMouseButton")return 2;
            if(name=="MiddleMouseButton")return 4;
            if(name=="ThumbMouseButton")return 5;
            if(name=="ThumbMouseButton2")return 6;
            string[] nums={"Zero","One","Two","Three","Four","Five","Six","Seven","Eight","Nine"};
            for(int i=0;i<10;i++) {
                if(name==nums[i])return 48+i;
                if(name=="NumPad"+nums[i])return 96+i;
            }
            if(name.Length==1 && name[0]>='A' && name[0]<='Z')return name[0];
            if(name=="Up"||name=="Down"||name=="Left"||name=="Right")
                return (int)Enum.Parse(typeof(Keys),name);
            return 0;
        }
        public static string Label(int v) {
            switch(v){case 0:return "—";case 32:return "空格";case 160:return "Shift";case 162:return "Ctrl";
            case 37:return "←";case 38:return "↑";case 39:return "→";case 40:return "↓";default:return ((Keys)v).ToString();}
        }
        static string Get(string s,string prop) {
            Match m=Regex.Match(s,@"\x00"+prop+@"\x00\x0d\x00\x00\x00EnumProperty\x00.{60,132}?EOptionsKeys::(\w+)\x00",RegexOptions.Singleline);
            if(!m.Success) throw new InvalidDataException("未识别键位 "+prop);
            return m.Groups[1].Value;
        }
        static bool ReadBool(string s,string prop) {
            Match m=Regex.Match(s,@"\x00"+prop+@"\x00\x0d\x00\x00\x00BoolProperty\x00.{8}(.)",RegexOptions.Singleline);
            if(!m.Success)throw new InvalidDataException("未识别选项 "+prop);
            return (m.Groups[1].Value[0]&16)!=0;
        }
        public static Profile Load() {
            Profile p=new Profile();
            try {
                string data;
                using(FileStream f=new FileStream(FileName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)) {
                    if(f.Length>2000000)throw new InvalidDataException("设置格式不符");
                    using(StreamReader r=new StreamReader(f,Encoding.GetEncoding(28591),false)) data=r.ReadToEnd();
                }
                if(!data.StartsWith("GVAS")) throw new InvalidDataException("设置正在写入");
                p.Mouse=ReadBool(data,"bIsMouseEnable");
                p.Camera=ReadBool(data,"bIsMouseCameraEnable");
                p.Expert=data.Contains("EOptionsControlTypes::Expert");
                var used=new HashSet<int>();
                for(int i=0;i<8;i++){
                    string n=Get(data,Fields[i]);
                    int key=VKey(n);
                    if(key<32||used.Contains(key))key=VKey(Get(data,Fields[i]+"2"));
                    if(key<32||!used.Add(key)) throw new InvalidDataException("请给 "+Fields[i]+" 绑定单独的键盘键");
                    p.Action[i]=key;
                }
                string look=Get(data,"CameraCtrlKey"),look2=Get(data,"CameraCtrlKey2");
                p.Look=VKey(look);p.Look2=VKey(look2);
                if((look!="None"&&p.Look==0)||(look2!="None"&&p.Look2==0)||used.Contains(p.Look)||used.Contains(p.Look2))
                    throw new InvalidDataException("请检查自由观察键");
            }catch(InvalidDataException e){p.Error=e.Message;}
             catch(Exception){p.Error="暂时读不到 AC8 的 System.sav";}
            return p;
        }
        public string Check(bool layout) {
            if(Error!="")return Error;
            if(!Expert)return "请先在游戏里选择专家操作";
            if(Mouse)return "请关闭「鼠标自机操作」，保留「鼠标镜头操作」";
            if(layout&&(Mixer.IsLayout(Look)||Mixer.IsLayout(Look2)))return "自由观察键与飞行键位重叠";
            return "";
        }
    }

    public sealed class Mixer {
        public readonly Jet Jet=new Jet();
        readonly Pulse px=new Pulse(),py=new Pulse();
        public bool Layout=true, Look;
        readonly bool[] physical=new bool[256];
        public int X,Y,Turn;
        public bool Gas,Slow;
        public static bool IsLayout(int k) {
            return k==87||k==83||k==65||k==68||k==32||k==160||k==162||(k>=37&&k<=40);
        }
        public void Set(int k,bool down){ if(k>0&&k<256)physical[k]=down; }
        public void Reset() {
            Array.Clear(physical,0,physical.Length);
            Jet.Reset();px.Reset();py.Reset();X=Y=Turn=0; Gas=Slow=Look=false;
        }
        public void Tick(Profile p,bool look) {
            Look=look;
            if(look) Jet.Reset();
            else Jet.Tick();
            bool[] pressed=new bool[8];
            for(int i=0;i<8;i++) {
                int v=p.Action[i];
                pressed[i]=(!Layout||!IsLayout(v))&&physical[v];
            }
            if(Layout) {
                pressed[0]|=physical[37]; pressed[1]|=physical[39];
                pressed[Profile.Down]|=physical[38]||physical[162];
                pressed[Profile.Up]|=physical[40]||physical[32];
                pressed[4]|=physical[65]; pressed[5]|=physical[68];
                pressed[6]|=physical[87]||physical[160]; pressed[7]|=physical[83];
            }
            int sx=(pressed[1]?1:0)-(pressed[0]?1:0);
            int sy=(pressed[3]?1:0)-(pressed[2]?1:0);
            if(pressed[0]||pressed[1]||look){px.Reset();X=sx;}else X=px.Tick(Jet.X);
            if(pressed[2]||pressed[3]||look){py.Reset();Y=sy;}else Y=py.Tick(Jet.Y);
            Turn=(pressed[5]?1:0)-(pressed[4]?1:0);
            Gas=pressed[6];Slow=pressed[7];
        }
        public int Mask() {
            return (X<0?1:X>0?2:0)|(Y<0?4:Y>0?8:0)|(Turn<0?16:Turn>0?32:0)|(Gas?64:0)|(Slow?128:0);
        }
    }
}
