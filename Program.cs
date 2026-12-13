using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Punkim;

public static class Program
{
	[STAThread]
	public static void Main()
	{
		bool createdNew;
		using Mutex mutex = new Mutex(true, "PunkimExternalPanel", out createdNew);
		if (!createdNew)
		{
			IntPtr handle = NativeMethods.FindWindow(null, "punkim external among us");
			if (handle != IntPtr.Zero)
			{
				NativeMethods.ShowWindow(handle, 9);
				NativeMethods.SetForegroundWindow(handle);
			}
			return;
		}

		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(false);
		Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
		{
			LogCrash(e.Exception);
			MessageBox.Show("O painel encontrou um erro:\n\n" + e.Exception.Message, "punkim external", MessageBoxButtons.OK, MessageBoxIcon.Error);
		};
		AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
		{
			LogCrash(e.ExceptionObject as Exception);
		};
		try
		{
			Application.Run(new MainForm());
		}
		catch (Exception ex)
		{
			LogCrash(ex);
			MessageBox.Show("O painel não pôde iniciar:\n\n" + ex.Message, "punkim external", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private static void LogCrash(Exception exception)
	{
		if (exception == null)
		{
			return;
		}
		try
		{
			File.AppendAllText(
				Path.Combine(ConfigStore.FolderPath, "crash.log"),
				"[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "]\n" + exception + "\n\n");
		}
		catch
		{
		}
	}
}
