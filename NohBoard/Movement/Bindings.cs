// ApexMovement, 2026-12-27: direct pre-recording Superglide setup.
// ApexMovement, 2026-12-26: support single-file startup, embedded assets and user data paths.
namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.Drawing;
    using System.IO;
    using System.Linq;
    using System.Windows.Forms;
    using System.Runtime.Serialization.Json;
    using System.Collections.Generic;

    public sealed class Bindings
    {
        public const int Down=256, Up=257;
        internal static readonly string[] Roles={"↓","↑","Space","W","S","A","D","Ctrl","Fire","ADS","3","1","2"};
        internal static string[] Titles=>new[]{Ui.T("Jump pulse","跳跃脉冲"),Ui.T("Forward pulse","前进脉冲"),Ui.T("Jump","跳跃"),Ui.T("Forward","前进"),Ui.T("Backward","后退"),Ui.T("Move left","向左"),Ui.T("Move right","向右"),Ui.T("Crouch","蹲下"),Ui.T("Fire","开火"),Ui.T("Aim down sights","开镜"),Ui.T("Holster","收起武器"),Ui.T("Weapon 1","武器 1"),Ui.T("Weapon 2","武器 2")};
        public int[] codes={Down,0,Up,0,32,0,87,0,83,0,65,0,68,0,162,67,1,0,2,0,51,0,49,0,50,0};
        public bool adsToggle, crouchToggle;
        // Independent physical bindings may intentionally overlap normal actions.
        public int sgJump=32,sgCrouch=162,sgFps=144;
        internal static bool CanBindGlide(int code){
            return code>0&&code<=Up&&code!=255&&code!=13&&code!=27&&code!=82;
        }
        internal static string FileName {get{return Path.Combine(Constants.DataPath,"ApexMovement.bindings.json");}}
        internal static int VirtualKey(int vk,int scan,bool ext)
        {
            if(vk==16)return scan==54?161:160;
            if(vk==17)return ext?163:162;
            if(vk==18)return ext?165:164;
            return vk;
        }
        internal static string Display(int code)
        {
            switch(code){
                case 0:return "—";case 1:return Ui.T("Left mouse","鼠标左键");case 2:return Ui.T("Right mouse","鼠标右键");case 4:return Ui.T("Middle mouse","鼠标中键");
                case 5:return Ui.T("Mouse 4","鼠标 4");case 6:return Ui.T("Mouse 5","鼠标 5");case 32:return Ui.T("Space","空格");
                case 160:return Ui.T("Left Shift","左 Shift");case 161:return Ui.T("Right Shift","右 Shift");case 162:return Ui.T("Left Ctrl","左 Ctrl");case 163:return Ui.T("Right Ctrl","右 Ctrl");
                case 164:return Ui.T("Left Alt","左 Alt");case 165:return Ui.T("Right Alt","右 Alt");case Down:return Ui.T("Wheel ↓","滚轮↓");case Up:return Ui.T("Wheel ↑","滚轮↑");
                default:return code>=48&&code<=57?((char)code).ToString():((Keys)code).ToString();
            }
        }
        internal string[] PrimaryLabels(){
            return Enumerable.Range(0,Roles.Length).Select(i=>Roles[i]+"="+Display(codes[i*2]!=0?codes[i*2]:codes[i*2+1])).ToArray();
        }
        internal bool Toggle(string k){return k=="ADS"?adsToggle:k=="Ctrl"&&crouchToggle;}
        internal void Validate()
        {
            if(codes==null||codes.Length!=Roles.Length*2||codes.Any(c=>c<0||c>Up||c==255))
                throw new InvalidDataException(Ui.T("Invalid bindings file. Restore defaults.","键位文件格式有误，请恢复默认。"));
            if(!CanBindGlide(sgJump)||!CanBindGlide(sgCrouch)||sgJump==sgCrouch||sgFps<30||sgFps>1000)
                throw new InvalidDataException(Ui.T("Check your Superglide jump, crouch and FPS settings.","请检查 Superglide 的跳跃键、蹲键和 FPS。"));
            var taken=new HashSet<int>();
            for(int i=0;i<codes.Length;i++){
                int c=codes[i];
                if(c!=0&&!taken.Add(c))throw new InvalidDataException(Ui.T("Duplicate binding for ","重复绑定 ")+Display(c));
                if(i>=4 && c>=Down)throw new InvalidDataException(Ui.T("Bind the wheel to one of the first two actions.","滚轮请绑定在前两行的脉冲动作。"));
                if(i%2==0 && (i<14 || i==16 || i==18) && c==0 && codes[i+1]==0)
                    throw new InvalidDataException(Ui.T("Bind this action first — ","请先绑定 ")+Titles[i/2]);
            }
        }
        public static Bindings Load()
        {
            if(!File.Exists(FileName))return new Bindings();
            using(var f=File.OpenRead(FileName)){
                var b=(Bindings)new DataContractJsonSerializer(typeof(Bindings)).ReadObject(f);
                // DataContractJsonSerializer supplies zero for fields absent from legacy JSON.
                if(b.sgJump==0 && b.sgCrouch==0){b.sgJump=32;b.sgCrouch=162;}
                if(b.sgFps==0)b.sgFps=144;
                b.Validate();return b;
            }
        }
        public void Save()
        {
            Validate();
            string tmp=FileName+".tmp";
            using(var f=File.Create(tmp))new DataContractJsonSerializer(typeof(Bindings)).WriteObject(f,this);
            if(File.Exists(FileName))File.Replace(tmp,FileName,null);else File.Move(tmp,FileName);
        }
    }

    internal sealed class BindingDialog : Form,IMessageFilter
    {
        private Bindings draft;
        private int armed=-1;
        private readonly Button[] slots=new Button[Bindings.Roles.Length*2];
        private readonly Dictionary<string,Button> modes=new Dictionary<string,Button>();
        private readonly Label status=new Label();
        private static readonly Color Red=Color.FromArgb(202,53,60), Stone=Color.FromArgb(43,49,59),
            Light=Color.FromArgb(179,194,211);
        private static string Help=>Ui.T("Click to bind · Wheel for first two rows · Right-click to clear · Esc to cancel · Duplicates swap","单击后按键，前两行可滚动滚轮　·　右击清空　·　Esc 取消　·　已占用的键会互换");
        private Button MakeButton(string caption,int x,int y,int width,Action click)
        {
            var b=new Button{Text=caption,Bounds=new Rectangle(x,y,width,31),FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=Stone,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(115,61,69);
            b.Click+=(s,e)=>click();Controls.Add(b);return b;
        }
        private void AddText(string text,int x,int y,int width,Color c)
        {
            Controls.Add(new Label{Text=text,Bounds=new Rectangle(x,y,width,31),ForeColor=c,TextAlign=ContentAlignment.MiddleLeft});
        }
        public BindingDialog()
        {
            Text=Ui.T("ApexMovement  /  Recording keybinds","ApexMovement  /  录制键位");StartPosition=FormStartPosition.CenterScreen;
            AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.FixedDialog;
            ClientSize=new Size(730,646);MinimizeBox=MaximizeBox=false;AutoScroll=true;
            BackColor=Color.FromArgb(21,25,33);ForeColor=Color.White;
            Font=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel);
            draft=new Bindings();string warning=null;
            try{draft=Bindings.Load();}catch(Exception){warning=Ui.T("Cannot read bindings. Saving defaults will replace your settings.","读取键位失败，当前显示默认值。保存后替换原配置。");}
            Controls.Add(new Panel{Bounds=new Rectangle(0,0,730,4),BackColor=Red});
            Controls.Add(new Label{Text=Ui.T("Keybinds","鼠标 / 键盘"),Bounds=new Rectangle(24,14,176,38),Font=new Font(Font.FontFamily,23,FontStyle.Bold,GraphicsUnit.Pixel)});
            AddText(Ui.T("For recordings and reviews only. Game settings stay unchanged.","录制与复盘使用这些键位，不修改游戏设置"),225,14,475,Light);
            AddText(Ui.T("Action","操作"),26,54,180,Light);AddText(Ui.T("Primary","主按键"),224,54,142,Light);
            AddText(Ui.T("Secondary","副按键"),392,54,135,Light);AddText(Ui.T("Mode","触发方式"),562,54,128,Light);
            for(int i=0;i<Bindings.Roles.Length;i++){
                string k=Bindings.Roles[i];int y=86+36*i;
                AddText(Bindings.Titles[i],26,y,193,i<2?Color.FromArgb(255,166,147):Color.White);
                for(int j=0;j<2;j++){
                    int pos=i*2+j;
                    var b=MakeButton("",224+168*j,y,160,()=>{
                        armed=pos;RefreshKeys();status.Text=Ui.T("Binding  ","正在绑定  ")+Bindings.Titles[pos/2]+Ui.T("  ·  Press a key or Esc to cancel","　·　按下新键，Esc 取消");
                    });
                    b.Name="slot"+pos;b.AccessibleName=Bindings.Titles[i]+(j==0?Ui.T(" primary","主键"):Ui.T(" secondary","副键"));
                    b.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right && armed<0){draft.codes[pos]=0;RefreshKeys();}};
                    slots[pos]=b;
                }
                if(k=="Ctrl"||k=="ADS")modes[k]=MakeButton("",560,y,144,()=>{
                    if(k=="ADS")draft.adsToggle=!draft.adsToggle;else draft.crouchToggle=!draft.crouchToggle;
                    RefreshKeys();
                });
                else AddText(i<2?Ui.T("Pulse","逐次触发"):i>=10?Ui.T("Press","按下"):Ui.T("Hold","按住"),566,y,132,Light);
            }
            status.Bounds=new Rectangle(24,556,690,32);status.TextAlign=ContentAlignment.MiddleLeft;
            Controls.Add(status);
            MakeButton(Ui.T("Defaults","恢复默认"),24,598,130,()=>{draft=new Bindings();RefreshKeys();});
            MakeButton(Ui.T("SG keys and FPS","SG 键位与帧率"),166,598,174,()=>{
                using(var form=new GlideBindingDialog(draft))form.ShowDialog(this);
            }).Name="glideBindings";
            MakeButton(Ui.T("Cancel","取消"),430,598,125,()=>DialogResult=DialogResult.Cancel);
            MakeButton(Ui.T("Save keys","保存键位"),565,598,139,()=>{
                try{draft.Save();DialogResult=DialogResult.OK;}
                catch(Exception ex){status.ForeColor=Color.Salmon;status.Text=ex.Message;}
            }).BackColor=Red;
            RefreshKeys();if(warning!=null)status.Text=warning;
            Shown+=(s,e)=>Application.AddMessageFilter(this);
            Deactivate+=(s,e)=>{armed=-1;RefreshKeys();};
            FormClosed+=(s,e)=>Application.RemoveMessageFilter(this);
            var area=Screen.FromPoint(Cursor.Position).WorkingArea;
            if(Height>area.Height){Width+=22;Height=area.Height;}
        }
        private void RefreshKeys()
        {
            status.ForeColor=Light;status.Text=Help;
            for(int p=0;p<slots.Length;p++){
                slots[p].Text=p==armed?Ui.T("Press a key…","按下按键…"):Bindings.Display(draft.codes[p]);
                slots[p].BackColor=p==armed?Red:Stone;
                slots[p].ForeColor=draft.codes[p]==0&&p!=armed?Light:Color.White;
            }
            foreach(var kv in modes){
                kv.Value.Text=draft.Toggle(kv.Key)?Ui.T("‹   Toggle   ›","‹   切换   ›"):Ui.T("‹   Hold   ›","‹   按住   ›");
                kv.Value.ForeColor=Color.FromArgb(255,181,155);
            }
        }
        public bool PreFilterMessage(ref Message msg)
        {
            if(armed<0||!ContainsFocus)return false;
            int code;
            switch(msg.Msg){
                case 0x100:case 0x104:
                    if((msg.LParam.ToInt64()&0x40000000)!=0)return true;
                    code=Bindings.VirtualKey((int)msg.WParam,(int)((msg.LParam.ToInt64()>>16)&255),(msg.LParam.ToInt64()&0x1000000)!=0);
                    if(code==27){armed=-1;RefreshKeys();return true;}
                    break;
                case 0x201:case 0x203:code=1;break;
                case 0x204:case 0x206:code=2;break;
                case 0x207:case 0x209:code=4;break;
                case 0x20B:case 0x20D:code=(msg.WParam.ToInt64()>>16)==1?5:6;break;
                case 0x20A:code=(short)(msg.WParam.ToInt64()>>16)>0?Bindings.Up:Bindings.Down;break;
                default:return false;
            }
            int target=armed;armed=-1;int other=Array.IndexOf(draft.codes,code);
            if((target>=4 && code>=256)||(other>=4 && draft.codes[target]>=256)){
                RefreshKeys();status.Text=Ui.T("Wheel input is reserved for the first two rows. Right-click to unbind first.","滚轮用于前两行脉冲动作。请先右击解除原绑定。");return true;
            }
            if(other>=0)draft.codes[other]=draft.codes[target];
            draft.codes[target]=code;RefreshKeys();
            if(other>=0 && other!=target)status.Text=Ui.T("Swapped  ","已调整  ")+Bindings.Titles[target/2]+Ui.T("  and  ","  和  ")+Bindings.Titles[other/2]+Ui.T(" bindings","  的绑定");
            return true;
        }
    }

    internal sealed class GlideBindingDialog : Form,IMessageFilter
    {
        private readonly Button[] fields=new Button[2];
        private readonly int[] codes;
        private readonly Label help=new Label();
        private int armed=-1;
        private readonly Color stone=Color.FromArgb(43,55,70);
        internal readonly CheckBox IncludeInReviews=new CheckBox{Name="sgTrack",AutoSize=true};
        internal GlideBindingDialog(Bindings target,int key=-1):this(target,key,false){}
        internal GlideBindingDialog(Bindings target,int key,bool recording){
            codes=new[]{target.sgJump,target.sgCrouch};
            Text=Ui.T("Superglide   /   Keys and FPS","Superglide   /   键位与帧率");StartPosition=FormStartPosition.CenterParent;
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
            AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(505,253);
            BackColor=Color.FromArgb(20,30,43);ForeColor=Color.White;
            Font=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel);
            for(int i=0;i<3;i++){
                int id=i;
                Controls.Add(new Label{Text=new[]{Ui.T("Jump","跳跃"),Ui.T("Crouch","蹲下"),Ui.T("Game FPS","游戏 FPS")}[i],Bounds=new Rectangle(24+157*i,22,145,26)});
                if(i==2)break;
                var b=fields[i]=new Button{Name="sg"+i,Bounds=new Rectangle(24+157*i,51,143,38),FlatStyle=FlatStyle.Flat};
                b.FlatAppearance.BorderSize=0;
                b.Click+=(s,e)=>Arm(id);Controls.Add(b);
            }
            var hz=new NumericUpDown{Name="sgFps",Bounds=new Rectangle(338,57,140,32),Minimum=30,Maximum=1000,
                Value=target.sgFps,BackColor=stone,ForeColor=Color.White,TextAlign=HorizontalAlignment.Center};
            Controls.Add(hz);
            help.Bounds=new Rectangle(24,109,465,74);help.ForeColor=Color.LightSteelBlue;Controls.Add(help);
            var ok=new Button{Name="sgAccept",Text=Ui.T("OK","确定"),Bounds=new Rectangle(338,193,143,38),BackColor=Color.FromArgb(45,107,171),FlatStyle=FlatStyle.Flat};
            ok.FlatAppearance.BorderSize=0;Controls.Add(ok);
            ok.Click+=(s,e)=>{target.sgJump=codes[0];target.sgCrouch=codes[1];target.sgFps=(int)hz.Value;DialogResult=DialogResult.OK;};
            var cancel=new Button{Text=Ui.T("Cancel","取消"),Bounds=new Rectangle(181,193,143,38),DialogResult=DialogResult.Cancel,BackColor=stone,FlatStyle=FlatStyle.Flat};
            cancel.FlatAppearance.BorderSize=0;Controls.Add(cancel);CancelButton=cancel;AcceptButton=ok;
            if(recording){
                ClientSize=new Size(505,290);
                ok.Top+=37;cancel.Top+=37;
                IncludeInReviews.Text=Ui.T("Include Superglide in reviews","在复盘中统计 Superglide");
                IncludeInReviews.Checked=Ui.Current.GlideStats;
                IncludeInReviews.Location=new Point(24,186);
                Controls.Add(IncludeInReviews);
                StartPosition=FormStartPosition.CenterScreen;
                Shown+=(s,e)=>{hz.Focus();hz.Select(0,hz.Text.Length);};
            }
            Arm(key);
            Shown+=(s,e)=>Application.AddMessageFilter(this);
            FormClosed+=(s,e)=>Application.RemoveMessageFilter(this);
            Deactivate+=(s,e)=>Arm(-1);
        }
        private void Arm(int i){
            armed=i;
            for(int k=0;k<2;k++){
                fields[k].Text=k==i?Ui.T("Press a key…","按下新键…"):Bindings.Display(codes[k]);
                fields[k].BackColor=k==i?Color.IndianRed:stone;
            }
            help.Text=i<0?Ui.T("Training and reviews share these keys and FPS.\nClick a key to rebind. Only pairs within 33 ms count.","训练场和复盘共用这组键位与帧率，填写游戏实际帧率。\n点击键名后按新键，间隔不超过 33 ms 才计入。"):Ui.T("Press a key, click a mouse button or scroll. Press Esc to cancel.","按下键盘或鼠标按键，或滚动滚轮。Esc 取消绑定。");
        }
        public bool PreFilterMessage(ref Message msg){
            if(armed<0||!ContainsFocus)return false;
            int code;
            switch(msg.Msg){
                case 256:case 260:
                    if((msg.LParam.ToInt64()&0x40000000)!=0)return true;
                    code=Bindings.VirtualKey((int)msg.WParam,(int)(msg.LParam.ToInt64()>>16)&255,(msg.LParam.ToInt64()&0x1000000)!=0);
                    break;
                case 513:case 515:code=1;break;
                case 516:case 518:code=2;break;
                case 519:case 521:code=4;break;
                case 523:case 525:code=msg.WParam.ToInt64()>>16==1?5:6;break;
                case 522:code=(short)(msg.WParam.ToInt64()>>16)>0?Bindings.Up:Bindings.Down;break;
                default:return false;
            }
            if(code==27){Arm(-1);return true;}
            if(!Bindings.CanBindGlide(code)){help.Text=Ui.T("Enter, Esc and R control training. Choose another key.","Enter、Esc 和 R 用于控制训练，请选择其他按键。");return true;}
            if(code==codes[1-armed])codes[1-armed]=codes[armed];
            codes[armed]=code;Arm(-1);return true;
        }
    }
}
