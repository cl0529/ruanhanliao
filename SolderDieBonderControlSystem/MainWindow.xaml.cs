using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using SolderDieBonderControlSystem.Common;
using SolderDieBonderControlSystem.Model;
using SolderDieBonderControlSystem.Service;

namespace SolderDieBonderControlSystem
{
	public partial class MainWindow : Window
	{
		private readonly DispatcherTimer _uiRefreshTimer;
		private readonly Random _rand = new Random ();
		private List<ProductionRecord> _tempRecordList = new List<ProductionRecord> ();

		public MainWindow ()
		{
			InitializeComponent ();
			InitSystemGlobal ();

			_uiRefreshTimer = new DispatcherTimer ();
			_uiRefreshTimer.Interval = TimeSpan.FromMilliseconds (100);
			_uiRefreshTimer.Tick += RefreshRuntimeDataToUI;
			_uiRefreshTimer.Start ();

			dpStart.SelectedDate = DateTime.Now.AddDays (-7);
			dpEnd.SelectedDate = DateTime.Now;
		}

		private void InitSystemGlobal ()
		{
			RecipeService.Instance.LoadAllRecipe ();
			IOService.Instance.HardwareSelfCheck ();
		}

		private void RefreshRuntimeDataToUI ( object sender, EventArgs e )
		{
			var data = RuntimeDataService.Instance.RunData;
			var runSvc = AutoRunService.Instance;

			bool canEditParam = UserAuthService.Instance.CanEditParam ()
				&& ( runSvc.Status == DeviceRunStatus.Idle || runSvc.Status == DeviceRunStatus.Stopped );
			ParamEditPanel.IsEnabled = canEditParam;

			if ( runSvc.Status == DeviceRunStatus.Idle || runSvc.Status == DeviceRunStatus.Stopped )
			{
				if ( data.RealHeadTemp > 25 ) data.RealHeadTemp -= 0.05;
				if ( data.RealStageTemp > 22 ) data.RealStageTemp -= 0.03;
				data.RealBondPressure = 0;
			}

			data.VacuumValue = IOService.Instance.IsVacuumOpen ? -78 + _rand.NextDouble () * 4 : 0;
			data.NitrogenFlowValue = IOService.Instance.IsNitrogenOpen ? 9.5 + _rand.NextDouble () * 1.5 : 0;

			string statusText = runSvc.Status switch
			{
				DeviceRunStatus.Idle => "Idle（待机）",
				DeviceRunStatus.Preheating => "Preheating（预热中）",
				DeviceRunStatus.Running => "Running（运行中）",
				DeviceRunStatus.Paused => "Paused（已暂停）",
				DeviceRunStatus.Stopped => "Stopped（已停止）",
				_ => "Idle"
			};
			txtDeviceState.Text = $"当前设备状态：{statusText}";

			txtAutoTaskInfo.Text = runSvc.IsRunning
				? $"自动运行中 已完成：{runSvc.FinishedNum}/{runSvc.TargetProductNum}"
				: "未启动批量自动任务";

			prodProgressBar.Value = runSvc.TotalProgress;
			txtProgressValue.Text = $"{runSvc.TotalProgress:F1} %";
			txtRemainTime.Text = $"{runSvc.RemainingSeconds:F1} 秒";

			txtAxisPos.Text = $"轴坐标：X={data.AxisXPos:F2}mm  Y={data.AxisYPos:F2}mm  Z={data.AxisZPos:F2}mm";
			txtTemp.Text = $"实时温度：焊头{data.RealHeadTemp:F1}℃  工作台{data.RealStageTemp:F1}℃";
			txtPressure.Text = $"实时压力：{data.RealBondPressure:F1} N";
			txtVacuum.Text = $"真空度：{Math.Abs (data.VacuumValue):F1} KPa（负压吸附）";
			txtNitrogen.Text = $"氮气流量：{data.NitrogenFlowValue:F1} L/min";
			txtTotalCount.Text = $"总产量：{data.TotalProductCount} PCS";
			txtGoodCount.Text = $"良品数：{data.GoodCount} PCS";
			txtNgCount.Text = $"不良数：{data.NgCount} PCS";
			txtYield.Text = $"实时良率：{data.YieldRate:F2} %";
			txtUph.Text = $"实时UPH产能：{data.UPH} PCS/H";

			chkVacuum.IsChecked = IOService.Instance.IsVacuumOpen;
			chkNitrogen.IsChecked = IOService.Instance.IsNitrogenOpen;
			chkEmerStop.IsChecked = IOService.Instance.ReadEmergencyStop ();

			lstSystemLog.ItemsSource = LogService.Instance.SystemLogList
				.Select (l => $"[{l.LogTime:HH:mm:ss}]【{l.LogType}】{l.OperUser}：{l.LogContent}");

			if ( UserAuthService.Instance.CurrentUser != null )
				txtLoginUser.Text = $"当前登录：{UserAuthService.Instance.CurrentUser.UserName} 角色：{UserAuthService.Instance.CurrentUser.Role}";
			else
				txtLoginUser.Text = "当前登录：未登录";

			if ( AutoRunService.Instance.HasCriticalAlarm )
			{
				AutoRunService.Instance.ClearCriticalAlarmFlag ();
				MessageBox.Show (AutoRunService.Instance.CriticalAlarmMsg,
					"安全保护触发", MessageBoxButton.OK, MessageBoxImage.Stop);
			}
		}

		#region 退出登录
		private void BtnLogout_Click ( object sender, RoutedEventArgs e )
		{
			var result = MessageBox.Show ("确定要退出登录吗？退出后将返回登录界面。",
				"确认退出登录", MessageBoxButton.OKCancel, MessageBoxImage.Question);
			if ( result == MessageBoxResult.OK )
			{
				UserAuthService.Instance.Logout ();
				( ( App ) Application.Current ).RestartLogin ();
			}
		}
		#endregion

		#region 主控按钮
		private async void BtnHomeAll_Click ( object sender, RoutedEventArgs e )
		{
			await MotionControlService.Instance.AllAxisHomeAsync ();
			RuntimeDataService.Instance.RunData.AxisXPos = 0;
			RuntimeDataService.Instance.RunData.AxisYPos = 0;
			RuntimeDataService.Instance.RunData.AxisZPos = 35;
			LogService.Instance.AddSystemLog (LogType.ManualOperate, "执行整机回零操作");
		}

		private async void BtnStartAuto_Click ( object sender, RoutedEventArgs e )
		{
			if ( AutoRunService.Instance.Status == DeviceRunStatus.Idle
				|| AutoRunService.Instance.Status == DeviceRunStatus.Stopped )
			{
				if ( int.TryParse (txtTargetNum.Text, out int num) )
					AutoRunService.Instance.TargetProductNum = num;
			}
			await AutoRunService.Instance.StartContinuousAutoRun ();
		}

		private void BtnPauseAuto_Click ( object sender, RoutedEventArgs e )
		{
			AutoRunService.Instance.PauseAutoRun ();
		}

		private void BtnStopAutoWork_Click ( object sender, RoutedEventArgs e )
		{
			AutoRunService.Instance.StopAutoRun ();
		}

		private void BtnStopAll_Click ( object sender, RoutedEventArgs e )
		{
			MotionControlService.Instance.StopAllMotion ();
			AutoRunService.Instance.StopAutoRun ();
			LogService.Instance.AddSystemLog (LogType.Alarm, "手动按下紧急停止");
		}

		private void BtnResetAlarm_Click ( object sender, RoutedEventArgs e )
		{
			AlarmService.Instance.ResetAllAlarm ();
			MessageBox.Show ("报警已复位");
		}

		private void BtnIoCheck_Click ( object sender, RoutedEventArgs e )
		{
			IOService.Instance.HardwareSelfCheck ();
			MessageBox.Show ("IO硬件自检完成");
		}

		private void BtnClearData_Click ( object sender, RoutedEventArgs e )
		{
			RuntimeDataService.Instance.ResetProductData ();
		}
		#endregion

		#region 手动轴控
		private void BtnXPlus_Click ( object sender, RoutedEventArgs e )
		{
			MotionControlService.Instance.JogMove (MotionAxisType.AxisX, true);
			RuntimeDataService.Instance.RunData.AxisXPos += 0.5;
		}
		private void BtnXMinus_Click ( object sender, RoutedEventArgs e )
		{
			MotionControlService.Instance.JogMove (MotionAxisType.AxisX, false);
			RuntimeDataService.Instance.RunData.AxisXPos -= 0.5;
		}
		private void BtnYPlus_Click ( object sender, RoutedEventArgs e )
		{
			MotionControlService.Instance.JogMove (MotionAxisType.AxisY, true);
			RuntimeDataService.Instance.RunData.AxisYPos += 0.5;
		}
		private void BtnYMinus_Click ( object sender, RoutedEventArgs e )
		{
			MotionControlService.Instance.JogMove (MotionAxisType.AxisY, false);
			RuntimeDataService.Instance.RunData.AxisYPos -= 0.5;
		}
		private void BtnZUp_Click ( object sender, RoutedEventArgs e )
		{
			MotionControlService.Instance.JogMove (MotionAxisType.AxisZHead, true);
			RuntimeDataService.Instance.RunData.AxisZPos += 1;
		}
		private void BtnZDown_Click ( object sender, RoutedEventArgs e )
		{
			MotionControlService.Instance.JogMove (MotionAxisType.AxisZHead, false);
			RuntimeDataService.Instance.RunData.AxisZPos -= 1;
		}
		#endregion

		#region 真空氮气
		private void BtnOpenVacuum_Click ( object sender, RoutedEventArgs e )
		{
			IOService.Instance.OpenVacuum ();
		}
		private void BtnCloseVacuum_Click ( object sender, RoutedEventArgs e )
		{
			IOService.Instance.CloseVacuum ();
		}
		private void BtnOpenN2_Click ( object sender, RoutedEventArgs e )
		{
			IOService.Instance.OpenNitrogen ();
		}
		private void BtnCloseN2_Click ( object sender, RoutedEventArgs e )
		{
			IOService.Instance.CloseNitrogen ();
		}
		#endregion

		#region 工艺参数
		private void BtnApplyParam_Click ( object sender, RoutedEventArgs e )
		{
			if ( !UserAuthService.Instance.CanEditParam () )
			{
				MessageBox.Show ("当前账号无修改工艺参数权限！", "权限不足",
					MessageBoxButton.OK, MessageBoxImage.Warning);
				return;
			}

			if ( AutoRunService.Instance.Status != DeviceRunStatus.Idle
				&& AutoRunService.Instance.Status != DeviceRunStatus.Stopped )
			{
				MessageBox.Show ("设备预热/运行/暂停状态无法修改参数，请先停止生产！", "状态不允许",
					MessageBoxButton.OK, MessageBoxImage.Warning);
				return;
			}

			double.TryParse (txtSetHeadTemp.Text, out double headTemp);
			double.TryParse (txtSetStageTemp.Text, out double stageTemp);
			double.TryParse (txtSetBondPress.Text, out double bondPress);
			int.TryParse (txtSetHoldTime.Text, out int holdTime);
			double.TryParse (txtSetSolderSpeed.Text, out double solderSpeed);
			double.TryParse (txtSetSolderVol.Text, out double solderVol);
			double.TryParse (txtSetN2Flow.Text, out double n2Flow);
			int.TryParse (txtTargetNum.Text, out int targetNum);

			if ( headTemp > AutoRunService.HeadTempMaxSafe )
			{
				MessageBox.Show ($"焊头温度设置超出安全上限！\n最大允许设置：{AutoRunService.HeadTempMaxSafe}℃\n当前输入：{headTemp}℃",
					"参数安全警告", MessageBoxButton.OK, MessageBoxImage.Stop);
				return;
			}
			if ( stageTemp > AutoRunService.StageTempMaxSafe )
			{
				MessageBox.Show ($"工作台温度设置超出安全上限！\n最大允许设置：{AutoRunService.StageTempMaxSafe}℃\n当前输入：{stageTemp}℃",
					"参数安全警告", MessageBoxButton.OK, MessageBoxImage.Stop);
				return;
			}
			if ( bondPress > AutoRunService.BondPressMaxSafe )
			{
				MessageBox.Show ($"固晶压力设置超出安全上限！\n最大允许设置：{AutoRunService.BondPressMaxSafe}N\n当前输入：{bondPress}N",
					"参数安全警告", MessageBoxButton.OK, MessageBoxImage.Stop);
				return;
			}

			var param = RuntimeDataService.Instance.CurrentProcessParam;
			List<string> changeList = new List<string> ();

			if ( Math.Abs (headTemp - param.HeadTemperature) > 0.001 )
			{
				changeList.Add ($"焊头温度从 {param.HeadTemperature:F1}℃ 改为 {headTemp:F1}℃");
				param.HeadTemperature = headTemp;
			}
			if ( Math.Abs (stageTemp - param.StageTemperature) > 0.001 )
			{
				changeList.Add ($"工作台温度从 {param.StageTemperature:F1}℃ 改为 {stageTemp:F1}℃");
				param.StageTemperature = stageTemp;
			}
			if ( Math.Abs (bondPress - param.BondPressure) > 0.001 )
			{
				changeList.Add ($"固晶压力从 {param.BondPressure:F1}N 改为 {bondPress:F1}N");
				param.BondPressure = bondPress;
			}
			if ( holdTime != param.HoldTime )
			{
				changeList.Add ($"保压时间从 {param.HoldTime}ms 改为 {holdTime}ms");
				param.HoldTime = holdTime;
			}
			if ( Math.Abs (solderSpeed - param.SolderSpeed) > 0.001 )
			{
				changeList.Add ($"画锡速度从 {param.SolderSpeed:F1}mm/s 改为 {solderSpeed:F1}mm/s");
				param.SolderSpeed = solderSpeed;
			}
			if ( Math.Abs (solderVol - param.SolderVolume) > 0.0001 )
			{
				changeList.Add ($"锡膏用量系数从 {param.SolderVolume:F3} 改为 {solderVol:F3}");
				param.SolderVolume = solderVol;
			}
			if ( Math.Abs (n2Flow - param.NitrogenFlow) > 0.001 )
			{
				changeList.Add ($"氮气流量从 {param.NitrogenFlow:F1}L/min 改为 {n2Flow:F1}L/min");
				param.NitrogenFlow = n2Flow;
			}
			if ( targetNum != AutoRunService.Instance.TargetProductNum )
			{
				changeList.Add ($"目标生产数量从 {AutoRunService.Instance.TargetProductNum} 改为 {targetNum}");
				AutoRunService.Instance.TargetProductNum = targetNum;
			}

			if ( changeList.Count == 0 )
			{
				MessageBox.Show ("所有参数均未发生改动，无需重复应用", "提示",
					MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}

			string logContent = "工艺参数修改：" + string.Join ("；", changeList);
			LogService.Instance.AddSystemLog (LogType.ParamModify, logContent);
			MessageBox.Show ($"参数应用成功，共修改 {changeList.Count} 项", "操作完成",
				MessageBoxButton.OK, MessageBoxImage.Information);
		}

		private void BtnSaveNewRecipe_Click ( object sender, RoutedEventArgs e )
		{
			if ( !UserAuthService.Instance.CanEditParam () )
			{
				MessageBox.Show ("无权限保存配方！");
				return;
			}
			MessageBox.Show ("自定义配方保存成功");
		}

		private void BtnLoadRecipe_Click ( object sender, RoutedEventArgs e )
		{
			var def = RuntimeDataService.Instance.CurrentProcessParam;
			txtSetHeadTemp.Text = def.HeadTemperature.ToString ();
			txtSetStageTemp.Text = def.StageTemperature.ToString ();
			txtSetBondPress.Text = def.BondPressure.ToString ();
			txtSetHoldTime.Text = def.HoldTime.ToString ();
			txtSetSolderSpeed.Text = def.SolderSpeed.ToString ();
			txtSetSolderVol.Text = def.SolderVolume.ToString ();
			txtSetN2Flow.Text = def.NitrogenFlow.ToString ();
			MessageBox.Show ("默认标准配方已加载到编辑区");
		}
		#endregion

		#region 视觉相关
		private void BtnConnectCam_Click ( object sender, RoutedEventArgs e )
		{
			VisionImageService.Instance.ConnectCamera ();
		}
		private void BtnDisConnectCam_Click ( object sender, RoutedEventArgs e )
		{
			VisionImageService.Instance.DisConnectCamera ();
		}
		private void BtnStartLive_Click ( object sender, RoutedEventArgs e )
		{
			VisionImageService.Instance.StartLiveView ();
		}
		private void BtnGrabImg_Click ( object sender, RoutedEventArgs e )
		{
			VisionImageService.Instance.GrabSingleImage ();
		}
		private void BtnSetExp_Click ( object sender, RoutedEventArgs e )
		{
			if ( int.TryParse (txtExposureSet.Text, out int expVal) )
				VisionImageService.Instance.SetExposure (expVal);
		}
		private void BtnHandEyeCal_Click ( object sender, RoutedEventArgs e )
		{
			if ( !UserAuthService.Instance.CanVisionSet () )
			{
				MessageBox.Show ("无标定权限！");
				return;
			}
			VisionService.Instance.HandEyeCalibration ();
		}
		private void BtnTemplateMatch_Click ( object sender, RoutedEventArgs e )
		{
			VisionImageService.Instance.MatchTemplatePos ();
		}
		private void BtnPixelCal_Click ( object sender, RoutedEventArgs e )
		{
			VisionService.Instance.PixelToMachineCal ();
		}
		#endregion

		#region 日志报表
		private void BtnClearSysLog_Click ( object sender, RoutedEventArgs e )
		{
			LogService.Instance.ClearAllLog ();
			MessageBox.Show ("系统日志已清空");
		}
		private void BtnQueryRecord_Click ( object sender, RoutedEventArgs e )
		{
			if ( !dpStart.SelectedDate.HasValue || !dpEnd.SelectedDate.HasValue )
			{
				MessageBox.Show ("请选择起止日期");
				return;
			}
			_tempRecordList = ProductionDataService.Instance.GetRecordByDate (dpStart.SelectedDate.Value, dpEnd.SelectedDate.Value);

			if ( _tempRecordList.Count == 0 )
			{
				lstProductionData.ItemsSource = null;
				MessageBox.Show ("该日期范围内没有找到生产记录。\n请先完整运行一批生产后再查询。", "查询结果",
					MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}

			lstProductionData.ItemsSource = _tempRecordList.Select (p =>
				$"批次号:{p.RecordId}  |  产品:{p.ProductCode}  |  总数:{p.TotalNum}  |  良率:{p.YieldRate:F2}%  |  操作人:{p.OperateUser}  |  结束时间:{p.EndTime:MM-dd HH:mm}");
		}
		private void BtnExportReport_Click ( object sender, RoutedEventArgs e )
		{
			if ( !UserAuthService.Instance.CanExportDataReport () )
			{
				MessageBox.Show ("请先登录账号");
				return;
			}
			SaveFileDialog sfd = new SaveFileDialog ();
			sfd.Filter = "文本报表|*.txt";
			if ( sfd.ShowDialog () == true )
			{
				ProductionDataService.Instance.ExportReport (sfd.FileName, _tempRecordList);
				MessageBox.Show ("报表导出成功！");
			}
		}
		#endregion
	}
}