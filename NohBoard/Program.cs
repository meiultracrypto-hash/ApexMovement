// ApexMovement, 2026-12-23: localize training link diagnostics.
// Modified for ApexMovement by meiultracrypto-hash (NohBoard v1.3.0).
// Handle training links and launch the trainer when overlay resources are absent.
// Local snapshot last modified 2026-12-20. Imported and documented 2026-12-22.
// Earlier individual edit dates are unavailable. See THIRD_PARTY_NOTICES.md.
/*
Copyright (C) 2016 by Eric Bataille <e.c.p.bataille@gmail.com>

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 2 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/

namespace ThoNohT.NohBoard
{
    using System;
    using System.Windows.Forms;
    using Forms;

    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            CrashHandler.Protect(() =>
            {
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) => CrashHandler.HandleException(e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => CrashHandler.HandleException((Exception)e.ExceptionObject);

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                if(args.Length!=0){
                    if(args.Length!=1)return;
                    using(var practice=Movement.Trainer.FromLink(args[0])){
                        if(practice!=null)Application.Run(practice);
                    }
                    return;
                }
                var linkError=Movement.Trainer.RegisterLink();
                if(linkError!="")MessageBox.Show(Ui.T("Review links are unavailable. Open Training from the context menu.\n","复盘跳转不可用，仍可从右键菜单打开训练场。\n")+linkError,"ApexMovement");
                // A copied executable can still provide training without the overlay data files.
                var root=AppDomain.CurrentDomain.BaseDirectory;
                if(!System.IO.File.Exists(System.IO.Path.Combine(root,"NohBoard.Hooking.dll")) ||
                   !System.IO.File.Exists(System.IO.Path.Combine(root,"clipper_library.dll")) ||
                   !System.IO.Directory.Exists(System.IO.Path.Combine(root,"keyboards"))){
                    using(var trainer=new Movement.Trainer())Application.Run(trainer);
                    return;
                }
                Application.Run(new MainForm());
            });
        }
    }
}
