using System;
using System.Globalization;
using AC8MouseFlight;
class Verify {
    static void Require(bool value,string msg) { if(!value)throw new Exception(msg); }
    static void Main() {
        // Fixed fixture for reproducible tests without AC8 or personal saves.
        var p=new Profile {Expert=true,Mouse=true,Camera=true,Look=70};
        int[] bindings={65,68,87,83,81,69,32,162};
        bindings.CopyTo(p.Action,0);
        Require(p.Check(true)!="","must block duplicate mouse");
        p.Mouse=false;Require(p.Check(true)=="","enable with native flight off");
        var m=new Mixer();
        int[] sources={37,39,38,40,65,68,87,83,32,160,162};
        int[] dest={0,1,2,3,4,5,6,7,3,6,2};
        for(int i=0;i<sources.Length;i++){
            m.Set(sources[i],true);m.Tick(p,false);
            Require(m.Mask()==1<<dest[i],"wrong route "+sources[i]);
            m.Set(sources[i],false);m.Tick(p,false);Require(m.Mask()==0,"release");
        }
        Require(Mixer.IsLayout(162),"left Ctrl must override original brake");
        m.Set(162,true);m.Set(83,true);m.Tick(p,false);
        Require(m.Y==-1&&m.Slow,"ctrl and brake");
        m.Set(83,false);m.Set(32,true);m.Tick(p,false);
        Require(m.Mask()==0,"ctrl and space cancel");
        m.Set(32,false);m.Tick(p,false);Require(m.Mask()==4,"ctrl resumes");
        m.Set(32,true);m.Set(162,false);m.Tick(p,false);Require(m.Mask()==8,"space resumes");
        m.Reset();m.Jet.Invert=true;m.Set(162,true);m.Jet.Feed(120,-130);m.Tick(p,false);
        Require(m.Mask()==6,"ctrl and mouse roll with inverted mouse");
        m.Set(162,false);m.Tick(p,false);Require(m.Y==1,"mouse takes over from ctrl");
        m.Reset();m.Jet.Invert=false;
        m.Set(87,true);m.Set(32,true);m.Set(65,true);m.Set(160,true);m.Jet.Feed(120,-130);m.Tick(p,false);
        Require(m.Mask()==(64+8+16+2),"mixed input");
        m.Set(87,false);m.Tick(p,false);Require(m.Gas,"shift ownership");
        m.Set(32,false);m.Tick(p,false);Require(m.Y<0,"mouse takes over");
        m.Tick(p,true);Require(m.Mask()==(64+16),"look blocks only mouse");
        m.Tick(p,false);Require(m.Mask()==(64+16),"no stale motion");
        m.Reset();Require(m.Mask()==0,"focus lost");
        m.Layout=false;
        for(int j=0;j<8;j++){
            m.Set(p.Action[j],true);m.Tick(p,false);Require(m.Mask()==(1<<j),"existing keys");
            m.Set(p.Action[j],false);m.Tick(p,false);Require(m.Mask()==0,"old release");
        }
        m.Reset();m.Jet.Invert=true;m.Jet.Feed(-100,100);m.Tick(p,false);Require(m.Mask()==5,"invert");
        m.Reset();m.Jet.Invert=false;
        string line;
        while((line=Console.ReadLine())!=null){
            if(line=="reset"){m.Reset();continue;}
            string[] s=line.Split(',');
            m.Jet.Sensitivity=int.Parse(s[2]);m.Jet.Feed(int.Parse(s[0]),int.Parse(s[1]));
            m.Tick(p,false);
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0:R},{1:R},{2},{3}",m.Jet.X,m.Jet.Y,m.X,m.Y));
        }
    }
}
