// ApexMovement, 2026-12-28. No background service or browser storage required.
namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.Diagnostics;
    using System.Collections.Generic;
    using System.Drawing;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Windows.Forms;

    internal sealed class ArchiveWindow : Form
    {
        private static string T(string en,string zh)=>Ui.T(en,zh);
        private readonly ListView rows=new ListView {View=View.Details,FullRowSelect=true,MultiSelect=false,
            HideSelection=false,Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle};
        private readonly ComboBox filter=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=138};
        private readonly TextBox search=new TextBox{Width=200};
        private readonly Label status=new Label{Dock=DockStyle.Bottom,Height=28,TextAlign=ContentAlignment.MiddleLeft};
        private readonly Button open=Btn(T("Open replay","打开回放")), edit=Btn(T("Edit / Save","编辑 / 保存")),
            remove=Btn(T("Remove","移出归档")), back=Btn(T("All samples","返回归档"));
        private readonly List<SequenceInfo> entries=new List<SequenceInfo>();
        private int skipped;
        private string usage;
        private Session original;
        private string source;
        private SequenceInfo Current => rows.SelectedItems.Count==0?null:(SequenceInfo)rows.SelectedItems[0].Tag;

        private static Button Btn(string text)
        {
            return new Button{Text=text,AutoSize=true,MinimumSize=new Size(96,30),FlatStyle=FlatStyle.System};
        }
        private static string Category(string label)
        {
            return label=="favorite"?T("Favorite","收藏"):label=="blacklist"?T("Blacklist","黑名单"):"—";
        }
        internal static bool HandleLink(string url)
        {
            if(url=="apexmovement://archive/" || url=="apexmovement://archive"){
                using(var window=new ArchiveWindow())window.ShowDialog();
                return true;
            }
            var m=Regex.Match(url,@"\Aapexmovement://archive/("+SequenceArchive.Id+@")/([0-9]{1,12})/(favorite|blacklist)/?\z");
            if(!m.Success)return false;
            try
            {
                string id=m.Groups[1].Value;
                long at=long.Parse(m.Groups[2].Value);
                var key=new SequenceInfo{source=id,at=at};
                Session data;
                SequenceInfo info;
                if(File.Exists(key.PathName))
                {
                    info=SequenceArchive.ReadInfo(key.PathName);
                    data=SequenceArchive.ReadReview(key.PathName);
                }
                else
                {
                    data=SequenceArchive.ReadReview(Path.Combine(Report.Folder,"Apex-"+id+".html"));
                    info=SequenceArchive.Groups(data,id).FirstOrDefault(x=>x.at==at);
                    if(info==null)throw SequenceArchive.Invalid();
                }
                Editor(null,data,info,m.Groups[3].Value);
            }
            catch(Exception ex)
            {
                MessageBox.Show(T("Use Sequence archive → Choose review to locate the original file.",
                    "可用「序列归档 → 选择复盘」定位原文件。")+"\n"+ex.Message,"ApexMovement");
            }
            return true;
        }

        private static void Editor(IWin32Window owner,Session data,SequenceInfo info,string label)
        {
            using(var f=new Form{Text=T("Sequence archive","序列归档")+"   /   "+info.Date,
                StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,
                MaximizeBox=false,MinimizeBox=false,AutoScaleMode=AutoScaleMode.Dpi,ClientSize=new Size(560,308)})
            {
                var caption=new Label{Left=18,Top=16,Width=524,Height=24,
                    Text="#"+info.number+"     "+info.Time+"     "+info.jumps+T(" jumps"," 跳")+"     "+T("Saved as  ","当前归档  ")+Category(info.label)};
                var route=new TextBox{Left=18,Top=45,Width=524,Text=info.route,ReadOnly=true};
                var choice=new ComboBox{Left=18,Top=83,Width=130,DropDownStyle=ComboBoxStyle.DropDownList};
                choice.Items.AddRange(new[]{Category("favorite"),Category("blacklist")});
                choice.SelectedIndex=label=="blacklist"?1:0;
                var prompt=new Label{Left=165,Top=87,Width=375,Text=T("Optional notes · What stood out?","研究备注（选填）")};
                var notes=new TextBox{Left=18,Top=119,Width=524,Height=84,Multiline=true,MaxLength=500,
                    ScrollBars=ScrollBars.Vertical,Text=info.note??""};
                var feedback=new Label{Left=18,Top=210,Width=524,Height=40,
                    Text=T("Saves the whole sequence. Your ratings and profile stay unchanged.","保存整组输入和轨迹，不影响判定和 Lurch 档案。")};
                var save=Btn(T("Save","保存"));
                var cancel=Btn(T("Cancel","取消"));
                cancel.DialogResult=DialogResult.Cancel;
                save.Location=new Point(338,261);
                cancel.Location=new Point(446,261);
                f.CancelButton=cancel;
                f.Controls.AddRange(new Control[]{caption,route,choice,prompt,notes,feedback,save,cancel});
                save.Click+=(s,e)=>{
                    try{
                        SequenceArchive.Save(data,info,choice.SelectedIndex==1?"blacklist":"favorite",notes.Text);
                        f.DialogResult=DialogResult.OK;
                    }catch(Exception ex){feedback.Text=ex.Message;}
                };
                f.ShowDialog(owner);
            }
        }

        internal ArchiveWindow()
        {
            Text=T("Sequence archive","序列归档")+"   /   ApexMovement";
            StartPosition=FormStartPosition.CenterScreen;
            AutoScaleMode=AutoScaleMode.Dpi;
            ClientSize=new Size(990,515);MinimumSize=new Size(850,400);
            Padding=new Padding(12);
            var top=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44};
            var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=43,Padding=new Padding(0,5,0,0)};
            var choose=Btn(T("Choose review…","选择复盘…"));
            var refresh=Btn(T("Refresh","刷新"));
            filter.Items.AddRange(new[]{T("All","全部"),Category("favorite"),Category("blacklist")});
            filter.SelectedIndex=0;
            top.Controls.AddRange(new Control[]{filter,new Label{AutoSize=true,Text=T("Search","搜索"),Margin=new Padding(12,7,2,0)},search,choose,back,refresh});
            actions.Controls.AddRange(new Control[]{open,edit,remove});
            Controls.AddRange(new Control[]{rows,top,actions,status});
            rows.Columns.Add(T("Category","分类"),90);
            rows.Columns.Add(T("Review","复盘时间"),155);
            rows.Columns.Add("#",45);
            rows.Columns.Add(T("First jump","首跳"),100);
            rows.Columns.Add(T("Jumps","跳数"),65);
            rows.Columns.Add(T("Directions","方向"),232);
            rows.Columns.Add(T("Notes","研究备注"),256);
            rows.SelectedIndexChanged+=(s,e)=>EnableButtons();
            rows.DoubleClick+=(s,e)=>{if(original==null)open.PerformClick();else edit.PerformClick();};
            choose.Click+=(s,e)=>SelectReview();
            back.Click+=(s,e)=>LoadView(null,null);
            refresh.Click+=(s,e)=>Reload();
            filter.SelectedIndexChanged+=(s,e)=>FilterList();
            search.TextChanged+=(s,e)=>FilterList();
            open.Click+=(s,e)=>Run(()=>{
                var file=Current.PathName;
                SequenceArchive.ReadInfo(file);
                Process.Start(new ProcessStartInfo(file){UseShellExecute=true});
            });
            edit.Click+=(s,e)=>Run(()=>{
                var item=Current;
                var data=original;
                if(File.Exists(item.PathName)){
                    item=SequenceArchive.ReadInfo(item.PathName);
                    data=SequenceArchive.ReadReview(item.PathName);
                }
                if(data==null)throw SequenceArchive.Invalid();
                Editor(this,data,item,item.label);
                Reload();
            });
            remove.Click+=(s,e)=>Run(()=>{
                var item=SequenceArchive.ReadInfo(Current.PathName);
                if(MessageBox.Show(this,item.Date+"   "+item.Time+"\n"+T("Delete this archived copy and its notes? The original review is unchanged.",
                    "删除这份归档和备注？原复盘不受影响。"),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                File.Delete(item.PathName);
                Reload();
            });
            Load+=(s,e)=>Reload();
        }
        private void Run(Action action)
        {
            try{action();}catch(Exception ex){status.Text=ex.Message;}
        }
        private void SelectReview()
        {
            Run(()=>{
                using(var picker=new OpenFileDialog{InitialDirectory=Report.Folder,Filter="ApexMovement|Apex-*.html"})
                {
                    if(picker.ShowDialog(this)!=DialogResult.OK)return;
                    var m=Regex.Match(Path.GetFileName(picker.FileName),@"\AApex-("+SequenceArchive.Id+@")\.html\z");
                    if(!m.Success)throw SequenceArchive.Invalid();
                    LoadView(SequenceArchive.ReadReview(picker.FileName),m.Groups[1].Value);
                }
            });
        }
        private void LoadView(Session data,string id)
        {
            original=data;source=id;
            search.Clear();filter.SelectedIndex=0;Reload();
        }
        private void EnableButtons()
        {
            edit.Enabled=Current!=null;
            open.Enabled=remove.Enabled=Current!=null && Current.label!=null;
        }
        private void Reload()
        {
            back.Visible=original!=null;
            entries.Clear();
            skipped=0;
            try
            {
                if(original!=null)
                {
                    foreach(var item in SequenceArchive.Groups(original,source))
                    {
                        try{entries.Add(File.Exists(item.PathName)?SequenceArchive.ReadInfo(item.PathName):item);}
                        catch(Exception){skipped++;}
                    }
                }
                else if(Directory.Exists(SequenceArchive.Folder))
                {
                    foreach(var file in Directory.GetFiles(SequenceArchive.Folder,"Clip-*.html").OrderByDescending(f=>f))
                    {
                        try{entries.Add(SequenceArchive.ReadInfo(file));}catch(Exception){skipped++;}
                    }
                }
                usage=Report.Usage();
                FilterList();
            }
            catch(Exception ex){rows.Items.Clear();EnableButtons();status.Text=ex.Message;}
        }
        private void FilterList()
        {
            rows.BeginUpdate();
            rows.Items.Clear();
            try
            {
                foreach(var entry in entries)Add(entry);
                status.Text=(original==null?T("Archive","归档"):source)+"   ·   "+rows.Items.Count+T(" sequences"," 组")+
                    (skipped==0?"":"   ·   "+skipped+T(" unreadable"," 份无法读取"))+"   ·   "+usage;
            }
            catch(Exception ex){status.Text=ex.Message;}
            finally{rows.EndUpdate();EnableButtons();}
        }
        private void Add(SequenceInfo item)
        {
            if(filter.SelectedIndex==1 && item.label!="favorite" || filter.SelectedIndex==2 && item.label!="blacklist")return;
            var values=new[]{Category(item.label),item.Date,item.number.ToString(),item.Time,item.jumps.ToString(),item.route,item.note??""};
            if(string.Join(" ",values).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)return;
            rows.Items.Add(new ListViewItem(values){Tag=item});
        }
    }
}
