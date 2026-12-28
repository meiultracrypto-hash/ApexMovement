using System;
using System.Reflection;
using ThoNohT.NohBoard.Movement;
class Demo
{
    static Analyzer a=new Analyzer();
    static void R(long t,int mode)
    {
        a.Input(t-201,"Ctrl","down");a.Input(t-150,"W","down");
        a.Input(t-45,"D","down");
        a.Input(t,"↓","wheel",-120);a.Input(t+19,"↓","wheel",-120);
        a.Input(t+23,"D","up");if(mode!=1)a.Input(t+30,"W","up");a.Input(t+36,"A","down");a.Input(t+51,"↑","wheel",120);
        if(mode==1)a.Input(t+67,"W","up");
        a.Input(t+73,"Ctrl","up");a.Input(t+92,"↑","wheel",120);
        a.Input(t+104,"↑","wheel",120);
        a.Input(t+242,"S","down");a.Input(t+273,"↑","wheel",120);
        if(mode==1){ a.Input(t+288,"S","up");a.Input(t+300,"A","up");return; }
        a.Input(t+288,"A","up");
        if(t==660000)a.Input(t+289,"↑","wheel",120);
        a.Input(t+291,"D","down");
        a.Input(t+322,"S","up");a.Input(t+347,"↑","wheel",120);
        if(mode==2){
            a.Input(t+456,"↑","wheel",120);a.Input(t+474,"↑","wheel",120);
        }
        a.Input(t+489,"D","up");
    }
    static void Front(long t,bool late=false){
        a.Input(t-100,"D","down");a.Input(t,"↓","wheel",-120);
        a.Input(t+41,"W","down");a.Input(t+82,"A","down");a.Input(t+114,"D","up");a.Input(t+135,"W","up");
        if(late){
            a.Input(t+151,"S","down");a.Input(t+189,"↑","wheel",120);a.Input(t+194,"↑","wheel",120);
            a.Input(t+195,"S","up");a.Input(t+247,"A","up"); return;
        }
        a.Input(t+163,"S","down");a.Input(t+163,"↑","wheel",120);
        a.Input(t+180,"↑","wheel",120);a.Input(t+198,"S","up");a.Input(t+245,"A","up");
    }
    static void Main(string[] args){
        bool english=args.Length!=0;
        a.Data.showFire=true;
        a.Data.sgJump=english?"Space":"空格";a.Data.sgCrouch=english?"Left Ctrl":"左 Ctrl";a.Data.sgFps=144;
        if(english){a.Data.primaryFirePresses=0;a.Data.secondaryFirePresses=0;}
        a.Data.sgCounts=new int[67];
        foreach(int delay in new[]{-5,0,2,3,3,4,4,5,5,5,6,6,6,6,7,7,7,8,9,16})a.Data.sgCounts[33+delay]++;
        a.Data.started=english?"Demo · Synthetic data":"模拟演示 · 非实战数据";a.Data.gameSeen=true;
        a.Input(4500,"ADS","down",0,english?"Right mouse":"鼠标右键"); a.Input(4970,"Fire","down",0,english?"Left mouse":"鼠标左键");
        Front(5280);a.Input(5750,"Fire","up",0,english?"Left mouse":"鼠标左键");R(5980,2);
        a.Input(6550,"ADS","up",0,english?"Right mouse":"鼠标右键");a.Input(6560,"Fire","down",0,english?"Left mouse":"鼠标左键");R(6680,0);
        a.Input(7200,"Fire","up",0,english?"Left mouse":"鼠标左键");a.Input(7400,"3","down");a.Input(7500,"3","up");
        a.Input(121300,"D","down");a.Input(121325,"Space","down");a.Input(121450,"S","down");a.Input(121479,"D","up");a.Input(121521,"A","down");a.Input(121540,"↑","wheel",120);a.Input(121555,"↑","wheel",120);a.Input(121585,"A","up");a.Input(121615,"S","up");a.Input(121710,"Space","up");
        a.Input(421000,"1","down");a.Input(421100,"1","up");R(450000,0);Front(620000,true);R(650000,1);R(660000,0);
        a.Input(800000,"Fire","down");a.Input(802350,"Fire","up");
        a.Input(900100,"W","down");a.Input(900500,"Ctrl","down");a.Input(900850,"Ctrl","up");
        a.Input(902200,"Ctrl","down");a.Input(902450,"↓","wheel");a.Input(902510,"Ctrl","up");
        a.Input(905000,"↓","wheel");a.Input(905330,"Ctrl","down");a.Input(905960,"Ctrl","up");
        a.Input(909000,"↓","wheel");a.Input(909720,"↓","wheel");a.Input(909920,"Ctrl","down");
        a.Input(910125,"↓","wheel");a.Input(910200,"Ctrl","up");a.Input(910220,"W","up");
        R(970000,2);R(978000,1);R(1140000,0);
        a.Input(1205000,"W","down");a.Input(1205040,"D","down");a.Input(1205200,"↓","wheel",-120);a.Input(1205290,"↑","wheel",120);a.Input(1205330,"W","up");
        a.Input(1205340,"D","up");a.Input(1205350,"A","down");a.Finish(1213000);
        typeof(Analyzer).Assembly.GetType("ThoNohT.NohBoard.Movement.Report").GetMethod("Write",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{a.Data,english?"demo-en.html":"demo.html"});
        Console.WriteLine(a.Total);
        a=new Analyzer();a.Data.started=english?"Demo":"模拟";a.Data.gameSeen=true;
        Front(1000);
        a.Input(1420,"A","down");a.Input(1430,"S","down");a.Input(1450,"↓","wheel",-120);
        a.Input(1500,"↑","wheel",120);a.Input(1515,"↑","wheel",120);a.Input(1860,"S","up");a.Input(1870,"Ctrl","down");
        a.Input(1900,"↓","wheel",-120);a.Input(2300,"A","up");a.Input(2300,"Ctrl","up");
        Front(2400);
        a.Input(3500,"S","down");a.Input(3510,"↓","wheel",-120);a.Input(3960,"↓","wheel",-120);
        a.Input(4030,"↑","wheel",120);a.Input(4045,"↑","wheel",120);a.Input(4070,"S","up");
        a.Input(5100,"W","down");a.Input(5110,"↓","wheel",-120);a.Input(5560,"↓","wheel",-120);
        a.Input(5610,"↑","wheel",120);a.Finish(6300);
        typeof(Analyzer).Assembly.GetType("ThoNohT.NohBoard.Movement.Report").GetMethod("Write",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{a.Data,english?"hops-en.html":"hops.html"});
        a=new Analyzer();a.Data.started="Demo";a.Data.gameSeen=true;
        a.Input(0,"D","down");a.Input(100,"↓","wheel",-120);a.Input(115,"↓","wheel",-120);
        a.Input(120,"W","down");a.Input(180,"A","down");a.Input(210,"D","up");a.Input(228,"W","up");
        a.Input(268,"↑","wheel",120);a.Input(279,"S","down");a.Input(280,"↑","wheel",120);
        a.Input(300,"↑","wheel",120);a.Input(380,"S","up");a.Finish(990);
        typeof(Analyzer).Assembly.GetType("ThoNohT.NohBoard.Movement.Report").GetMethod("Write",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{a.Data,english?"wheel-en.html":"wheel.html"});
    }
}
