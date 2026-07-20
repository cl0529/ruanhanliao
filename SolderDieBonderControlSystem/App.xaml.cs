using System.Windows;
using SolderDieBonderControlSystem.Service;

namespace SolderDieBonderControlSystem
{
	public partial class App : Application
	{
		/// <summary>
		/// 对应 App.xaml 中的 Startup="Application_Startup"
		/// </summary>
		private void Application_Startup ( object sender, StartupEventArgs e )
		{
			// 显示登录窗口
			ShowLoginWindow ();
		}

		/// <summary>
		/// 注销后重新启动登录流程
		/// </summary>
		public void RestartLogin ()
		{
			if ( Application.Current.MainWindow is MainWindow mainWindow )
			{
				mainWindow.Close ();
			}
			ShowLoginWindow ();
		}

		private void ShowLoginWindow ()
		{
			var loginWindow = new LoginWindow ();
			bool? result = loginWindow.ShowDialog ();

			if ( result == true )
			{
				var mainWindow = new MainWindow ();
				Application.Current.MainWindow = mainWindow;
				mainWindow.Show ();
			}
			else
			{
				Shutdown ();
			}
		}
	}
}