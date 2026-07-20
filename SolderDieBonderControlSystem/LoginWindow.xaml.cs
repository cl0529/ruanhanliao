using System.Windows;
using SolderDieBonderControlSystem.Service;

namespace SolderDieBonderControlSystem
{
	/// <summary>
	/// 系统登录窗口后台逻辑
	/// 负责账号密码输入、登录校验、取消登录操作
	/// </summary>
	public partial class LoginWindow : Window
	{
		/// <summary>
		/// 对外只读获取输入用户名
		/// </summary>
		public string UserName => txtUser.Text.Trim ();

		/// <summary>
		/// 对外只读获取输入密码
		/// </summary>
		public string Pwd => txtPwd.Password.Trim ();

		public LoginWindow ()
		{
			InitializeComponent ();
		}

		/// <summary>
		/// 登录按钮点击事件
		/// </summary>
		private void BtnLogin_Click ( object sender, RoutedEventArgs e )
		{
			// 调用权限服务完成账号密码校验
			bool loginOk = UserAuthService.Instance.Login (UserName, Pwd);
			if ( loginOk )
			{
				// 登录成功，设置对话框结果为true，通知App进入主界面
				this.DialogResult = true;
				this.Close ();
			}
			else
			{
				// 登录失败弹窗提示
				MessageBox.Show ("账号或密码错误！", "登录失败",
					MessageBoxButton.OK, MessageBoxImage.Error);
			}
		}

		/// <summary>
		/// 取消登录按钮
		/// </summary>
		private void BtnCancel_Click ( object sender, RoutedEventArgs e )
		{
			// 设置对话框结果为false，直接退出程序
			this.DialogResult = false;
			this.Close ();
		}
	}
}