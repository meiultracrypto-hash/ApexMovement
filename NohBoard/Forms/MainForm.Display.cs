namespace ThoNohT.NohBoard.Forms
{
    using System;
    using System.Drawing;
    using System.Linq;
    using System.Runtime.InteropServices;
    using System.Windows.Forms;
    using Extra;
    using Hooking.Interop;
    using Keyboard.ElementDefinitions;

    public partial class MainForm
    {
        // Reserve a dark, non-neutral color instead of removing green from the keys.
        private static readonly Color CanvasKey = Color.FromArgb(1, 0, 2);
        private readonly ToolStripMenuItem transparentItem = new ToolStripMenuItem("透明背景");
        private readonly ToolStripMenuItem autoHideItem = new ToolStripMenuItem("自动隐藏边框和标题栏");
        private Padding hiddenFrame;
        private bool frameRevealed;

        private bool TransparentCanvas => !this.TransparencyKey.IsEmpty;

        private Rectangle FramedBounds
        {
            get
            {
                var bounds = this.Bounds;
                if (this.FormBorderStyle != FormBorderStyle.None) return bounds;
                return new Rectangle(bounds.Left - this.hiddenFrame.Left, bounds.Top - this.hiddenFrame.Top,
                    bounds.Width + this.hiddenFrame.Horizontal, bounds.Height + this.hiddenFrame.Vertical);
            }
        }

        private void InitializeDisplayMenu()
        {
            this.MainMenu.Items.Insert(1, this.transparentItem);
            this.MainMenu.Items.Insert(2, this.autoHideItem);
            this.autoHideItem.ToolTipText = "左键单击窗口或原标题栏显示边框，左键单击窗口外再次隐藏。";
            this.transparentItem.CheckOnClick = this.autoHideItem.CheckOnClick = true;
            this.transparentItem.Click += this.DisplayOptionClicked;
            this.autoHideItem.Click += this.DisplayOptionClicked;
            this.MainMenu.Opening += (sender, args) =>
            {
                var available = GlobalSettings.CurrentDefinition?.Elements.Count > 0 && !this.mnuToggleEditMode.Checked;
                this.autoHideItem.Enabled = this.transparentItem.Enabled = available;
                this.autoHideItem.Checked = GlobalSettings.Settings.AutoHideFrame;
                this.transparentItem.Checked = GlobalSettings.Settings.TransparentBackground;
            };
        }

        private void DisplayOptionClicked(object sender, EventArgs args)
        {
            this.menuOpen = false;
            if (sender == this.autoHideItem) this.frameRevealed = false;
            GlobalSettings.Settings.TransparentBackground = this.transparentItem.Checked;
            GlobalSettings.Settings.AutoHideFrame = this.autoHideItem.Checked;
            this.ApplyDisplayOptions();
            this.ResetBackBrushes();
            GlobalSettings.Save();
        }

        private void ApplyDisplayOptions()
        {
            // Keep the editor and an empty layout accessible, including blank areas.
            var editing = this.mnuToggleEditMode.Checked;
            var available = !editing && GlobalSettings.CurrentDefinition?.Elements.Count > 0;
            var autoHide = available && GlobalSettings.Settings.AutoHideFrame;
            if (!autoHide) this.frameRevealed = false;
            HookManager.FilterLeftDown = autoHide ? (Func<Point, bool>)this.FilterFrameClick : null;
            if (autoHide || GlobalSettings.CurrentDefinition?.Elements.Any(x => !(x is KeyboardKeyDefinition)) == true)
                HookManager.EnableMouseHook();
            else
                HookManager.DisableMouseHook();

            this.TransparencyKey = available && GlobalSettings.Settings.TransparentBackground ? CanvasKey : Color.Empty;
            ImageCache.TransparentCanvas = this.TransparentCanvas;
            this.SetFrameStyle(autoHide && !this.frameRevealed ? FormBorderStyle.None :
                editing ? FormBorderStyle.Sizable : FormBorderStyle.FixedSingle);
        }

        private void SetFrameStyle(FormBorderStyle style)
        {
            if (this.FormBorderStyle == style) return;
            // A resizable editor frame is wider than the normal title bar. Always
            // measure the normal frame for the restore area and saved coordinates.
            if (style == FormBorderStyle.None && this.FormBorderStyle == FormBorderStyle.Sizable)
                this.SetFrameStyle(FormBorderStyle.FixedSingle);

            // Preserve the screen position of the keyboard, including across restarts.
            var client = this.RectangleToScreen(this.ClientRectangle);
            if (style == FormBorderStyle.None)
                this.hiddenFrame = new Padding(client.Left - this.Left, client.Top - this.Top,
                    this.Right - client.Right, this.Bottom - client.Bottom);

            this.FormBorderStyle = style;
            this.ClientSize = client.Size;
            var offset = this.PointToScreen(Point.Empty);
            this.Location = new Point(this.Left + client.Left - offset.X, this.Top + client.Top - offset.Y);
        }

        // The existing low-level mouse hook also sees clicks through color-keyed pixels.
        // Defer window changes until after the hook returns.
        private bool FilterFrameClick(Point physical)
        {
            if (!this.Visible || !this.Enabled || this.WindowState != FormWindowState.Normal ||
                this.MainMenu.Visible || this.IsDisposed || !this.IsHandleCreated) return false;

            var inside = this.ContainsFramePoint(physical);
            if (inside == this.frameRevealed) return false;
            if (inside && !this.IsExposedAt(physical)) return false;

            this.BeginInvoke(new Action(() =>
            {
                if (this.IsDisposed || HookManager.FilterLeftDown == null || this.WindowState != FormWindowState.Normal)
                    return;
                this.frameRevealed = inside;
                this.SetFrameStyle(inside ? FormBorderStyle.FixedSingle : FormBorderStyle.None);
                if (inside) this.Activate();
            }));
            return inside;
        }

        // Hook points are physical pixels. Convert two points inside the window
        // because Windows may refuse to convert a point over the removed caption.
        private bool ContainsFramePoint(Point physical)
        {
            var bounds = this.Bounds;
            var start = bounds.Location;
            var end = new Point(bounds.Right - 1, bounds.Bottom - 1);
            try
            {
                if (!LogicalToPhysicalPointForPerMonitorDPI(this.Handle, ref start) ||
                    !LogicalToPhysicalPointForPerMonitorDPI(this.Handle, ref end))
                    return this.FramedBounds.Contains(physical);
            }
            catch (EntryPointNotFoundException)
            {
                // Before Windows 8.1, the legacy API handles DPI virtualization.
                PhysicalToLogicalPoint(this.Handle, ref physical);
                return this.FramedBounds.Contains(physical);
            }
            var scaleX = (end.X - start.X) / (double)Math.Max(1, bounds.Width - 1);
            var scaleY = (end.Y - start.Y) / (double)Math.Max(1, bounds.Height - 1);
            var frame = this.FramedBounds;
            return physical.X >= start.X + Math.Round((frame.Left - bounds.Left) * scaleX)
                && physical.X < start.X + Math.Round((frame.Right - bounds.Left) * scaleX)
                && physical.Y >= start.Y + Math.Round((frame.Top - bounds.Top) * scaleY)
                && physical.Y < start.Y + Math.Round((frame.Bottom - bounds.Top) * scaleY);
        }

        private bool IsExposedAt(Point physical)
        {
            // If another window covers NohBoard, let it receive its own clicks.
            const int DwmwaCloaked = 14;
            int cloaked;
            if (Environment.OSVersion.Version.Major >= 6 &&
                DwmGetWindowAttribute(this.Handle, DwmwaCloaked, out cloaked, sizeof(int)) == 0 && cloaked != 0)
                return false;
            var hit = GetAncestor(WindowFromPhysicalPoint(physical), 2 /* GA_ROOT */);
            if (hit == IntPtr.Zero) return false;
            if (hit == this.Handle) return true;
            var window = GetTopWindow(IntPtr.Zero);
            for (var i = 0; i < 1024 && window != IntPtr.Zero; i++)
            {
                if (window == hit) return false;
                if (window == this.Handle) return true;
                window = GetWindow(window, 2 /* GW_HWNDNEXT */);
            }
            return false;
        }

        [DllImport("user32.dll")]
        private static extern bool LogicalToPhysicalPointForPerMonitorDPI(IntPtr handle, ref Point point);
        [DllImport("user32.dll")]
        private static extern bool PhysicalToLogicalPoint(IntPtr handle, ref Point point);
        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPhysicalPoint(Point point);
        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr handle, uint flags);
        [DllImport("user32.dll")]
        private static extern IntPtr GetTopWindow(IntPtr handle);
        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr handle, uint command);
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr handle, int attribute, out int value, int size);
    }
}
