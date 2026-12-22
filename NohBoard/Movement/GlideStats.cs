namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.Linq;

    // Only a histogram is retained. Signed delay = crouch down - jump down.
    public sealed class GlideStats
    {
        public const int PairLimit=33;
        private readonly int[] bins=new int[PairLimit*2+1];
        public int Samples {get;private set;}
        internal int[] Counts {get{return bins;}}
        private int heldMask;
        private int firstTime;
        private bool? firstJump;
        private bool locked;
        public void BreakPair(){firstJump=null;locked=false;heldMask=0;}
        // Physical edges are shared by the trainer and recorder, before remapping or toggle logic.
        internal void Edge(bool jump,bool press,bool pulse,int time){
            int bit=jump?1:2;
            if(!pulse){
                if(((heldMask&bit)!=0)==press)return;
                if(press)heldMask|=bit;else heldMask&=~bit;
            }
            if(press)Press(jump,time);
            if(heldMask==0)Release();
        }
        public void Clear(){BreakPair();Array.Clear(bins,0,bins.Length);Samples=0;}
        public void Release(){locked=false;}
        public void Press(bool jump,int time)
        {
            if(locked)return;
            uint elapsed=unchecked((uint)(time-firstTime));
            if(!firstJump.HasValue||elapsed>PairLimit || firstJump.Value==jump){
                firstJump=jump;firstTime=time;return;
            }
            int dt=(int)elapsed*(jump?-1:1);
            bins[dt+PairLimit]++;Samples++;
            firstJump=null;locked=true;
        }
        public int Count(int t){return Math.Abs(t)>PairLimit?0:bins[PairLimit+t];}
        public int Quantile(double q){
            if(Samples==0)return 0;
            int rank=Math.Max(1,(int)Math.Ceiling(q*Samples));
            for(int i=0;i<bins.Length;i++)if((rank-=bins[i])<=0)return i-PairLimit;
            return PairLimit;
        }
        public int[] Peaks(){
            int max=bins.Max();
            return max==0?new int[0]:Enumerable.Range(-PairLimit,bins.Length).Where(i=>Count(i)==max).ToArray();
        }
        // With uniform frame phase, the chance of spanning exactly one boundary
        // rises to one frame then drops to zero at two. ApexMovement caps the estimate at 99%.
        public static double Chance(int dt,int fps){
            return Math.Max(0,Math.Min(0.99,1-Math.Abs(dt*fps/1000.0-1)));
        }
        public double Expected(int fps){
            if(Samples==0)return 0;
            double sum=0;
            for(int t=1;t<=PairLimit;t++)sum+=Count(t)*Chance(t,fps);
            return sum/Samples;
        }
    }
}
