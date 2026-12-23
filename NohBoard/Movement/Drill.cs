﻿namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.Collections.Generic;

    public enum Practice { Turn, Free, Glide }
    public enum Phase { Idle, Ready, Live, Pass, Fail }

    public sealed class Drill
    {
        private static readonly string[] EnglishNames={"Forward","Front-right","Right","Back-right","Back","Back-left","Left","Front-left"};
        private static readonly string[] ChineseNames={"前","右前","右","右后","后","左后","左","左前"};
        public static string[] Names=>Ui.Chinese?ChineseNames:EnglishNames;
        public const int Duration=400;
        private const int W=1,S=2,A=4,D=8;
        public Practice Mode;
        public Phase State;
        public int Start=2,Step=-1,Prep=1000,Speed=5;
        public bool Series;
        public int Attempts,Wins,Streak,Best,Full,Decay,TotalFull,TotalDecay;
        public int Elapsed,Remaining,Warning,Worst,Pulses,Blocked,Last=-1,Current=-1;
        public readonly List<int> Trail=new List<int>();
        public readonly List<string> Chords=new List<string>();
        public string Fault="";
        public string Hand {get;private set;}="—";
        public long Epoch;
        private int mask,first,axis,stage;
        private int progress;
        private bool crossed,simulated,tapReleased;
        private bool invalid;
        private int EndKey {get{return first==D?A:D;}}
        private bool Front {get{return axis==W;}}
        private bool Free {get{return Mode==Practice.Free;}}
        public bool Conflict {get{return Blocked>0&&Pulses<Analyzer.RecoveryCount;}}
        public string Match {get{
            if(!Free)return State==Phase.Pass?Title(Start,Plan.IsFront):"";
            return !invalid&&stage==6&&!Conflict&&Fault==""?Title(first==D?2:6,Front):"";
        }}
        public static string Title(int start,bool front){return (start==2?Ui.T("Right → Left · ","右→左"):Ui.T("Left → Right · ","左→右"))+(front?Ui.T("Front Rotation","前旋"):Ui.T("Back Rotation","后旋"));}
        public sealed class Cue {
            public readonly int Key,Due;
            public readonly bool Tap;
            public int Hit=-1,Deviation;
            public Cue(int key,int due,bool tap=false){Key=key;Due=due;Tap=tap;}
            public string Letter {get{switch(Math.Abs(Key)){case W:return "W";case S:return "S";case A:return "A";default:return "D";}}}
            public string Text {get{return Letter+(Tap?"":Key>0?"↓":"↑");}}
            public string Verb {get{return Due<0?Ui.T("Pre-hold","预按"):Tap?Ui.T("Tap","点按"):Key>0?Ui.T("Press","按下"):Ui.T("Release","松开");}}
        }
        public sealed class Rhythm {
            public readonly Cue[] Cues;
            public readonly int DownEnd=68,UpStart=150,UpEnd=221;
            public readonly bool IsFront;
            public const int Tolerance=20;
            public Rhythm(int side,bool front){
                int a=side==2?D:A,b=12-a;
                IsFront=front;
                Cues=front?new[]{new Cue(a,-1),new Cue(W,0),new Cue(b,75),new Cue(-a,100),
                    new Cue(-W,125),new Cue(S,UpStart,true)}:
                    new[]{new Cue(a,-1),new Cue(S,0),new Cue(b,75),new Cue(-a,100),new Cue(-S,200)};
            }
            public Cue Next {get{return Array.Find(Cues,c=>c.Hit<0);}}
            // A step is late once its tolerance has passed. A second missed beat turns it red.
            public int Grade(int index,int elapsed){
                Cue cue=Cues[index];bool pending=cue.Hit<0;
                if(cue.Deviation>0)return cue.Deviation==1?2:3;
                if(pending&&cue!=Next)return 0;
                int time=pending?elapsed:cue.Hit;
                int due=Math.Max(0,cue.Due);
                if(time<=due+Tolerance)return pending?0:1;
                int second=index>0&&index+1<Cues.Length?Cues[index+1].Due:due+25;
                return time<=second+Tolerance?2:3;
            }
            // Match edges, not complete snapshots. Repeated edges cannot move a hit
            // or consume a later release before its window opens.
            public void Note(int before,int after,int time){
                bool preceding=true;
                for(int i=0;i<Cues.Length;i++){
                    Cue cue=Cues[i];
                    if(cue.Hit>=0)continue;
                    int bit=Math.Abs(cue.Key);
                    bool edge=((before^after)&bit)!=0&&((after&bit)!=0)==(cue.Key>0);
                    // Front S and W can briefly overlap on the final handoff.
                    bool handoff=cue.Tap&&Cues[3].Hit>=0;
                    if(edge&&(preceding||handoff||time>=cue.Due-Tolerance))cue.Hit=time;
                    else preceding=false;
                }
            }
            public void MarkDeviation(int changed,int gap){
                for(int i=Cues.Length-1;i>=1;i--){
                    Cue cue=Cues[i];
                    if(cue.Hit>=0&&(changed&Math.Abs(cue.Key))!=0){
                        cue.Deviation=Math.Max(cue.Deviation,gap);
                        return;
                    }
                }
            }
        }
        public Rhythm Plan=new Rhythm(2,true);
        public int At(int i){return (Start+Step*i+8)%8;}
        public static int Gap(int a,int b){int n=Math.Abs(a-b);return Math.Min(n,8-n);}
        public static int Direction(int keys,bool up){
            int x=((keys&D)!=0?1:0)-((keys&A)!=0?1:0);
            int y=((keys&W)!=0||up?1:0)-((keys&S)!=0?1:0);
            if(y>0)return x<0?7:x>0?1:0;
            if(y<0)return x<0?5:x>0?3:4;
            return x<0?6:x>0?2:-1;
        }
        private void ClearRound(){
            if(!Free)Plan=new Rhythm(Start,At(2)==0);
            progress=0;crossed=simulated=tapReleased=false;
            Full=Decay=0;Fault="";Elapsed=Remaining=Warning=Worst=Pulses=Blocked=0;
            first=Free?0:Plan.Cues[0].Key;
            axis=Free?0:Plan.Cues[1].Key;
            stage=0;invalid=false;Last=-1;Trail.Clear();Chords.Clear();Current=Direction(mask,false);Hand=mask==0?"—":Chord(false);
        }
        public void Cancel(bool clearStats=false){
            State=Phase.Idle;mask=0;ClearRound();Streak=0;
            if(clearStats)Attempts=Wins=Best=TotalFull=TotalDecay=0;
        }
        public void Begin(long time,int start,int step){
            Streak=0;Start=start;Step=step;ClearRound();State=Phase.Ready;
            Epoch=time+Math.Max(0,Math.Min(2000,Prep));Tick(time);
        }
        private void Error(string reason,int level){
            if(Fault==""||level>Worst)Fault=reason;
            Warning=Math.Max(Warning,level);Worst=Math.Max(Worst,level);
        }
        private string Chord(bool up){
            string side=((mask&D)!=0?"D":"")+((mask&A)!=0?"A":"");
            string v=((mask&W)!=0?"W":"")+((mask&S)!=0?"S":"");
            string text=side+v;
            if(side.Length==2)text=first==A?"A"+v+"D":"D"+v+"A";
            if(axis==S && (Free?stage>=3:progress>=2) && mask==(EndKey|S))text="S"+side;
            return text+(up?"↑":"");
        }

        private void RememberChord(bool up){
            if(mask==0&&!up)return;
            string label=Chord(up);
            if(Chords.Count==0||Chords[Chords.Count-1]!=label)Chords.Add(label);
        }
        // Free practice still identifies exact physical presets and real wheel pulses.
        private void RecordFree(bool up){
            if(State!=Phase.Live)return;
            if(!invalid&&stage==0&&(mask!=0||up))first=mask;
            RememberChord(up);
            if(!invalid && (mask!=0||up)){
                if(stage==0){
                    if(up || first!=D&&first!=A)invalid=true;
                    else stage=1;
                }else if(stage==1){
                    axis=mask&(W|S);
                    if(up || (axis!=W&&axis!=S) || mask!=(first|axis))invalid=true;
                    else stage=2;
                }else if(stage==2){
                    if(!up && mask==(A|D|axis))stage=3;else invalid=true;
                }else if(stage==3){
                    if(!up && mask==(EndKey|axis))stage=4;else invalid=true;
                }else if(stage==4){
                    if(up && mask==(EndKey|S))stage=5;
                    else if(!Front || (mask!=EndKey && mask!=(EndKey|W|S) && mask!=(EndKey|S)))invalid=true;
                }else if(stage==5){
                    if(!up&&mask==EndKey)stage=6;
                    else if(!up||mask!=(EndKey|S))invalid=true;
                }else invalid=true;
            }
            Current=Direction(mask,up);
            Observe(0);
        }
        private bool ReadyForRoll {get{
            return !Free&&crossed&&Plan.Cues[3].Hit>=0&&mask==(EndKey|S);
        }}
        private bool AwaitRoll {get{return ReadyForRoll&&!Front&&!simulated;}}
        private void Roll(){
            simulated=true;
            RememberChord(true);
            Current=Direction(mask,true);
            Observe(0);
        }
        // Keep every change in the net direction. Only new guided advances count
        // toward the four turns; a retrace within this transition is harmless.
        private void Observe(int changed){
            Warning=0;
            if(Current<0||Current==Last)return;
            int gap=Last<0?0:Gap(Last,Current);
            if(gap>1)Error(Names[Last]+" → "+Names[Current]+Ui.T("   Turn ","   转角 ")+(gap*45)+"°",gap==2?1:2);
            bool advance=Free;
            if(!Free){
                if(progress<4&&Current==At(progress+1)){
                    progress++;
                    advance=true;
                }else if(Current!=At(progress)&&(progress==0||Current!=At(progress-1))){
                    int distance=Gap(Current,At(progress));
                    Plan.MarkDeviation(changed,distance);
                    Error(Ui.T("Off course by ","方向偏离 ")+distance*45+"°",Math.Min(2,distance));
                }
                if(gap>1)Plan.MarkDeviation(changed,gap);
            }
            if(advance&&gap==1){if(Elapsed<=200)Full++;else Decay++;}
            Trail.Add(Current);Last=Current;
        }
        private bool Complete {get{
            return Plan.Next==null&&crossed&&progress==4&&simulated&&
                (!Front||tapReleased)&&mask==EndKey;
        }}
        private void Physical(int before){
            if(State==Phase.Live){
                if(Free)RecordFree(false);
                else{
                    Plan.Note(before,mask,Elapsed);
                    RememberChord(false);
                    if(mask==(A|D|axis))crossed=true;
                    if(Front&&(before&S)!=0&&(mask&S)==0&&Plan.Cues[5].Hit>=0)tapReleased=true;
                    bool pulse=ReadyForRoll&&(Front||simulated||Elapsed>=Plan.UpStart);
                    // Backspin first passes through the diagonal, even when the
                    // simulated forward input is already due in this same frame.
                    Current=Direction(mask,pulse&&Front);
                    Observe(before^mask);
                    if(pulse){
                        if(Front){simulated=true;RememberChord(true);}
                        else Roll();
                    }
                    if(Complete&&Fault=="")Finish();
                }
            }
            Hand=mask==0?"—":Chord(false);
        }
        private void Finish(){
            if(Free){
                if(Trail.Count<2)Error(Ui.T("Make at least one 45° turn","至少完成一次 45° 换向"),1);
                if(Conflict)Error(Ui.T("W overlap. Valid follow-up pulses below ","W 与滚轮前进重叠，后续有效上滚不足 ")+Analyzer.RecoveryCount+Ui.T(""," 次"),2);
            }else if(!Complete&&Fault==""){
                var next=Plan.Next;
                if(next!=null)Error(Ui.T("Missed  ","缺少  ")+next.Verb+" "+next.Letter,1);
                else if(!crossed)Error(Ui.T("Missing ","缺少 ")+Plan.Cues[0].Letter+Plan.Cues[1].Letter+Plan.Cues[2].Letter+Ui.T(" chord"," 同按"),1);
                else if(Front&&!tapReleased)Error(Ui.T("Release S after tapping","点按 S 后请松开"),1);
                else Error(Ui.T("End direction missed","未到达终点方向"),1);
            }
            Attempts++;TotalFull+=Full;TotalDecay+=Decay;
            if(Fault!=""){State=Phase.Fail;Streak=0;return;}
            State=Phase.Pass;Wins++;if(Series){Streak++;Best=Math.Max(Best,Streak);}
        }
        private void OpenWindow(){
            State=Phase.Live;
            // An axis pressed slightly before GO may already be held with the starting key.
            if(!Free && mask==(Plan.Cues[0].Key|Plan.Cues[1].Key)){
                int held=mask;mask=Plan.Cues[0].Key;Physical(0);
                int side=mask;mask=held;Physical(side);
            }else Physical(0);
        }
        public void Tick(long time){
            if(State==Phase.Ready){
                Remaining=(int)Math.Max(0,Epoch-time);if(Remaining>0)return;
                OpenWindow();
            }
            if(State!=Phase.Live)return;
            int next=(int)Math.Min(Duration,Math.Max(0,time-Epoch)*Math.Max(1,Math.Min(10,Speed))/10);
            if(AwaitRoll&&next>=Plan.UpStart){
                Elapsed=Plan.UpStart;Roll();
            }
            Elapsed=next;if(next>=Duration)Finish();
        }
        public void Keys(long time,int keys){
            Tick(time);if(mask==keys)return;
            if(State==Phase.Live&&AwaitRoll&&keys==EndKey)Roll();
            int before=mask;mask=keys;
            if(State==Phase.Pass||State==Phase.Fail){
                // A completed round may chain immediately. Keep its remaining trace
                // visible until the next jump or timeout without scoring it twice.
                if(!Free&&State==Phase.Pass&&(time-Epoch)*Speed<Duration*10){
                    Hand=mask==0?"—":Chord(false);
                    Current=Direction(mask,false);
                    if(Current>=0&&Current!=Last){Trail.Add(Current);Last=Current;}
                }
                return;
            }
            Current=Direction(mask,false);Physical(before);
        }
        public void Forward(long time){
            Tick(time);if(State!=Phase.Live || !Free)return;
            if((mask&W)!=0){Blocked++;Pulses=0;return;}
            if(Direction(mask,true)>=0)Pulses++;
            RecordFree(true);
        }
        public void Jump(long time){
            Tick(time);if(!Series)return;
            if(Free&&State==Phase.Live&&Trail.Count>1)Finish();
            if(State!=Phase.Pass)return;
            if(!Free){Start=At(4);Step=-Step;}
            ClearRound();Epoch=time;OpenWindow();
        }
    }
}
