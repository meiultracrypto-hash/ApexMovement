namespace ThoNohT.NohBoard.Forms
{
    using System;
    using System.Drawing;
    using System.IO;
    using System.Windows.Forms;

    public partial class MainForm
    {
        private void ShowAbout(object sender, EventArgs e)
        {
            using (var window = new Form
            {
                Text = Ui.T("About ApexMovement and licenses","关于 ApexMovement 与许可"),
                Icon = this.Icon,
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(740, 480),
                MinimumSize = new Size(500, 360)
            })
            {
                var tabs = new TabControl { Dock = DockStyle.Fill };
                var summary = new Label
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    Padding = new Padding(8),
                    Text = "ApexMovement " + ApexBuild.Display + Ui.T("   ·   Independently maintained by meiultracrypto-hash\r\n","   ·   meiultracrypto-hash 独立维护\r\n") +
                        Ui.T("Unofficial derivative of NohBoard v1.3.0 by Eric “ThoNohT” Bataille and contributors.\r\n","衍生自 Eric “ThoNohT” Bataille 及贡献者的 NohBoard v1.3.0，非官方发行。\r\n") +
                        Ui.T("Redistributable and modifiable under GNU GPL v2, without warranty to the extent permitted by law.","可以按 GNU GPL 第 2 版条款修改和再分发。在适用法律允许的范围内不提供担保。")
                };
                AddNotice(tabs, "GNU GPL v2", "LICENSE");
                AddNotice(tabs, Ui.T("Contributors","贡献者"), "AUTHORS.md");
                AddNotice(tabs, Ui.T("Third-party notices","第三方声明"), "THIRD_PARTY_NOTICES.md");
                window.Controls.Add(tabs);
                window.Controls.Add(summary);
                window.ShowDialog(this);
            }
        }

        private static void AddNotice(TabControl tabs, string title, string filename)
        {
            var path = Path.Combine(Constants.ExePath, filename);
            string text;
            try { text = File.ReadAllText(path); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                text = Ui.T("Cannot read ","无法读取 ") + filename + Ui.T(". Check that all files were extracted.\r\n","。请检查是否已完整解压程序。\r\n") + e.Message;
            }
            var page = new TabPage(title);
            page.Controls.Add(new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Text = text.Replace("\r\n", "\n").Replace("\n", "\r\n")
            });
            tabs.TabPages.Add(page);
        }
    }
}
