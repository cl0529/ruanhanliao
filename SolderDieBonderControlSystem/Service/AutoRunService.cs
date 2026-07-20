// 引用系统基础功能库：时间、异步任务、随机数等
using System;
using System.Threading.Tasks;
// 引用项目自己的公共枚举、模型、服务层
using SolderDieBonderControlSystem.Common;
using SolderDieBonderControlSystem.Model;

namespace SolderDieBonderControlSystem.Service
{
	/// <summary>
	/// 【设备运行状态枚举】
	/// 用固定的几个选项表示设备当前处于什么阶段，避免用字符串写错
	/// </summary>
	public enum DeviceRunStatus
	{
		Idle,       // 空闲待机：没干活，等着发指令
		Preheating, // 预热中：正在升温，还没到可以生产的温度
		Running,    // 运行中：正式生产芯片
		Paused,     // 已暂停：生产中途暂停，进度还保留着
		Stopped     // 已停止：任务结束，进度清零，下次启动是新任务
	}

	/// <summary>
	/// 【自动运行服务】
	/// 核心业务类：管预热、生产、暂停停止、进度计算、报警检测
	/// 采用单例模式：整个程序只有一个实例，所有地方共用同一份状态
	/// </summary>
	public class AutoRunService
	{
		// ========== 单例实例 ==========
		// 静态只读实例，全程序唯一，外面通过 AutoRunService.Instance 调用
		public static AutoRunService Instance { get; } = new AutoRunService ();

		// ========== 公共状态属性（外面可以读，内部才能改） ==========
		/// <summary>
		/// 当前设备运行状态
		/// </summary>
		public DeviceRunStatus Status { get; private set; } = DeviceRunStatus.Idle;

		/// <summary>
		/// 目标生产总数量：用户设置的要做多少颗芯片
		/// </summary>
		public int TargetProductNum { get; set; }

		/// <summary>
		/// 已经完成的芯片数量
		/// </summary>
		public int FinishedNum { get; private set; }

		// ========== 私有常量（固定不变的参数，集中在这里方便修改） ==========
		/// <summary>
		/// 单颗芯片加工总时长，单位：毫秒
		/// 3000毫秒 = 3秒做一颗芯片，符合软焊料固晶的真实节拍
		/// </summary>
		private const int SingleChipMs = 3000;

		/// <summary>
		/// 焊头绝对安全温度上限，单位：℃
		/// 硬件级保护，超过这个温度立刻停机，防止烧坏设备
		/// </summary>
		public const double HeadTempMaxSafe = 250.0;

		/// <summary>
		/// 工作台绝对安全温度上限，单位：℃
		/// </summary>
		public const double StageTempMaxSafe = 120.0;

		/// <summary>
		/// 预热达标容差，单位：℃
		/// 温度进入「设定值±3℃」就算预热完成，可以开始生产
		/// 工业上固晶机标称精度一般就是±3℃
		/// </summary>
		private const double TempQualifiedTolerance = 3.0;

		/// <summary>
		/// 温度超差报警阈值，单位：℃
		/// 生产阶段温度偏离设定值超过5℃就触发报警
		/// </summary>
		private const double TempAlarmThreshold = 5.0;

		/// <summary>
		/// 预热超时时间，单位：秒
		/// 超过60秒还没达到目标温度，判定加热可能有故障，报警并停止
		/// </summary>
		private const int PreheatTimeoutSeconds = 60;

		/// <summary>
		/// 固晶压力绝对安全上限，单位：牛顿N
		/// 超过这个压力大概率会压碎芯片，立刻报警
		/// </summary>
		public const double BondPressMaxSafe = 50.0;

		/// <summary>
		/// 压力超差比例
		/// 实际压力超过设定值的20%，触发压力过大警告
		/// </summary>
		private const double PressureOverRatio = 0.2;

		/// <summary>
		/// 基础不良率，10%
		/// 每颗芯片独立随机判定是否不良，单批次良率会自然波动
		/// 真实工厂里就是这样，不是固定每10颗必坏1颗
		/// </summary>
		private const double DefectRateBase = 0.1;

		/// <summary>
		/// 温度偶发故障概率，0.3%
		/// 每一步有0.3%的概率出现温度异常漂移，模拟真实设备的偶发干扰
		/// </summary>
		private const double TempFaultProbability = 0.003;

		// ========== 私有字段 ==========
		/// <summary>
		/// 当前这颗芯片已经加工了多少毫秒
		/// 用来计算单颗进度和总体进度
		/// </summary>
		private int _currentChipElapsedMs;

		/// <summary>
		/// 预热开始的时间戳，单位：毫秒
		/// 用来计算预热了多久，判断是否超时
		/// </summary>
		private double _preheatStartTimeMs;

		/// <summary>
		/// 严重报警标志位
		/// true表示触发了要停机的严重报警，用来通知界面弹警告框
		/// </summary>
		public bool HasCriticalAlarm { get; private set; }

		/// <summary>
		/// 严重报警的具体文字内容
		/// </summary>
		public string CriticalAlarmMsg { get; private set; }

		// 随机数生成器：全局只用一个实例，避免频繁新建导致随机数不随机
		private readonly Random _tempRand = new Random ();
		private readonly Random _pressRand = new Random ();

		// ========== 核心方法：启动自动生产 ==========
		/// <summary>
		/// 启动连续自动生产
		/// 支持两种场景：
		/// 1. 空闲/停止状态启动 = 开新批次，清零进度
		/// 2. 暂停状态启动 = 续跑，接着之前的进度继续做
		/// </summary>
		public async Task StartContinuousAutoRun ()
		{
			// 每次启动先清掉上一次的严重报警标记
			HasCriticalAlarm = false;
			CriticalAlarmMsg = string.Empty;

			// ---------- 情况1：新任务启动 ----------
			if ( Status == DeviceRunStatus.Idle || Status == DeviceRunStatus.Stopped )
			{
				// 清零所有计数和进度
				FinishedNum = 0;
				_currentChipElapsedMs = 0;
				RuntimeDataService.Instance.ResetProductData ();
				// 记录预热开始的时间点
				_preheatStartTimeMs = Environment.TickCount;

				// 从全局参数里读取当前设定的工艺参数
				var param = RuntimeDataService.Instance.CurrentProcessParam;
				// 写一条启动日志，方便追溯
				LogService.Instance.AddSystemLog (LogType.ProductionStart,
					$"新批次生产启动，目标数量：{TargetProductNum}，焊头设定{param.HeadTemperature}℃，工作台设定{param.StageTemperature}℃");

				// 状态切换为预热中
				Status = DeviceRunStatus.Preheating;
				LogService.Instance.AddSystemLog (LogType.ManualOperate, "进入预热阶段，等待温度达标");
			}
			// ---------- 情况2：暂停后续跑 ----------
			else if ( Status == DeviceRunStatus.Paused )
			{
				LogService.Instance.AddSystemLog (LogType.ManualOperate, "恢复生产，继续当前批次");
				Status = DeviceRunStatus.Running;
			}
			// ---------- 已经在运行/预热了，重复点启动就直接返回，啥也不做 ----------
			else if ( Status == DeviceRunStatus.Running || Status == DeviceRunStatus.Preheating )
			{
				return;
			}

			// ========== 第一步：预热循环 ==========
			// 只要状态是预热中，就一直循环升温，直到达标、停止、超时
			while ( Status == DeviceRunStatus.Preheating )
			{
				// 每50毫秒走一次循环，模拟实时采样
				await Task.Delay (50);

				// 如果中途被停止了，直接跳出预热循环
				if ( Status == DeviceRunStatus.Stopped ) break;

				// 执行一次预热温度更新（升温或降温）
				UpdatePreheatingTemperature ();

				// 拿到当前实时数据和设定参数
				var data = RuntimeDataService.Instance.RunData;
				var param = RuntimeDataService.Instance.CurrentProcessParam;

				// 强制温度不能超过安全上限，硬保护
				data.RealHeadTemp = Math.Min (data.RealHeadTemp, HeadTempMaxSafe);
				data.RealStageTemp = Math.Min (data.RealStageTemp, StageTempMaxSafe);

				// 检测绝对温度上限，触发了就立刻停机
				if ( CheckAbsoluteTempAlarm () )
				{
					StopAutoRun ();
					break;
				}

				// ========== 重点修改：预热阶段只报高温，不报低温 ==========
				CheckTemperatureAlarm ();

				// 计算预热已经进行了多少秒
				double preheatElapsedSec = ( Environment.TickCount - _preheatStartTimeMs ) / 1000.0;
				// 超过设定的超时时间还没好，触发超时报警并停止
				if ( preheatElapsedSec >= PreheatTimeoutSeconds )
				{
					AlarmService.Instance.TriggerAlarm ($"预热超时：{PreheatTimeoutSeconds}秒仍未达到目标温度，任务自动终止");
					StopAutoRun ();
					break;
				}

				// 计算实际目标温度（如果设定值超过安全上限，就以上限为目标）
				double targetHead = Math.Min (param.HeadTemperature, HeadTempMaxSafe);
				double targetStage = Math.Min (param.StageTemperature, StageTempMaxSafe);

				// 判断两个温度是不是都进入了达标区间
				bool headQualified = Math.Abs (data.RealHeadTemp - targetHead) <= TempQualifiedTolerance;
				bool stageQualified = Math.Abs (data.RealStageTemp - targetStage) <= TempQualifiedTolerance;

				// 都达标了，预热结束，进入正式生产
				if ( headQualified && stageQualified )
				{
					Status = DeviceRunStatus.Running;
					LogService.Instance.AddSystemLog (LogType.ManualOperate,
						$"温度达标：焊头{data.RealHeadTemp:F1}℃，工作台{data.RealStageTemp:F1}℃，正式开始生产");
					break;
				}
			}

			// 预热阶段如果被停止了，直接结束方法，不往下走生产循环
			if ( Status == DeviceRunStatus.Stopped ) return;

			// ========== 第二步：正式生产循环 ==========
			// 没做完、没停止，就一直循环做芯片
			while ( FinishedNum < TargetProductNum && Status != DeviceRunStatus.Stopped )
			{
				// 如果是暂停状态，就空转等待，不加工
				while ( Status == DeviceRunStatus.Paused )
				{
					await Task.Delay (50);
					if ( Status == DeviceRunStatus.Stopped ) break;
				}
				if ( Status == DeviceRunStatus.Stopped ) break;

				// 每50毫秒推进一次加工进度
				await Task.Delay (50);
				_currentChipElapsedMs += 50;

				// 更新生产阶段的温度（稳态波动+偶发故障）
				UpdateRunningTemperature ();
				// 更新生产阶段的压力
				UpdateRunningPressure ();

				// 报警检测：绝对温度超上限就停机
				if ( CheckAbsoluteTempAlarm () )
				{
					StopAutoRun ();
					break;
				}
				// 报警检测：温度相对超差
				CheckTemperatureAlarm ();
				// 报警检测：压力过大
				CheckPressureAlarm ();

				// ---------- 单颗芯片加工完成 ----------
				if ( _currentChipElapsedMs >= SingleChipMs )
				{
					// 清零当前颗的计时，开始下一颗
					_currentChipElapsedMs = 0;
					// 完成数量+1
					FinishedNum++;

					var data = RuntimeDataService.Instance.RunData;
					data.TotalProductCount++;

					// ========== 真随机良莠判定 ==========
					// 生成0~1之间的随机数，大于不良率就算良品
					double randomVal = _tempRand.NextDouble ();
					if ( randomVal >= DefectRateBase )
					{
						data.GoodCount++;
					}
					else
					{
						data.NgCount++;
					}

					// 实时计算良率，保留2位小数
					if ( data.TotalProductCount > 0 )
						data.YieldRate = Math.Round (( double ) data.GoodCount / data.TotalProductCount * 100, 2);

					// 真空每隔一颗开关一次，模拟取晶-放晶的动作
					if ( FinishedNum % 2 == 0 )
						IOService.Instance.OpenVacuum ();
					else
						IOService.Instance.CloseVacuum ();
				}
			}

			// ========== 生产全部正常完成 ==========
			if ( FinishedNum >= TargetProductNum )
			{
				// 切回空闲状态
				Status = DeviceRunStatus.Idle;
				// 关掉真空
				IOService.Instance.CloseVacuum ();

				// 组装一条生产记录，存到本地文件
				var param = RuntimeDataService.Instance.CurrentProcessParam;
				var record = new ProductionRecord
				{
					RecordId = $"PRO{DateTime.Now:yyyyMMddHHmmss}",
					ProductCode = param.ProductCode,
					StartTime = DateTime.Now.AddSeconds (-FinishedNum * 3),
					EndTime = DateTime.Now,
					TotalNum = FinishedNum,
					GoodNum = RuntimeDataService.Instance.RunData.GoodCount,
					NgNum = RuntimeDataService.Instance.RunData.NgCount,
					YieldRate = RuntimeDataService.Instance.RunData.YieldRate,
					SetHeadTemp = param.HeadTemperature,
					SetBondPress = param.BondPressure,
					OperateUser = UserAuthService.Instance.CurrentUser?.UserName ?? "未知",
					Remark = $"焊头{param.HeadTemperature}℃ 压力{param.BondPressure}N"
				};
				// 保存记录
				ProductionDataService.Instance.SaveProductionRecord (record);
				// 写完成日志
				LogService.Instance.AddSystemLog (LogType.ProductionFinish,
					$"批次生产完成，总产量{FinishedNum}，良率{record.YieldRate:F2}%");
			}
		}

		// ========== 辅助方法：预热阶段温度控制 ==========
		/// <summary>
		/// 预热阶段双向温控
		/// 当前温度 < 设定值 → 升温
		/// 当前温度 > 设定值 → 降温（有余热的场景）
		/// 升温速率是类S型：温差大升得快，接近目标升得慢，模拟真实PID温控
		/// </summary>
		private void UpdatePreheatingTemperature ()
		{
			var data = RuntimeDataService.Instance.RunData;
			var param = RuntimeDataService.Instance.CurrentProcessParam;

			// ---------- 焊头温度控制 ----------
			// 计算设定值和当前值的差：正数表示要升温，负数表示要降温
			double headDiff = param.HeadTemperature - data.RealHeadTemp;
			if ( headDiff > 0 )
			{
				// 温差越大，升温越快
				if ( headDiff > 20 )
					data.RealHeadTemp += 0.4 + _tempRand.NextDouble () * 0.1;
				else if ( headDiff > 10 )
					data.RealHeadTemp += 0.2 + _tempRand.NextDouble () * 0.08;
				else if ( headDiff > 3 )
					data.RealHeadTemp += 0.08 + _tempRand.NextDouble () * 0.04;
				else
					data.RealHeadTemp += 0.02 + _tempRand.NextDouble () * 0.02;
			}
			else
			{
				// 温度太高了，缓慢降温
				double coolRate = Math.Abs (headDiff) > 10 ? 0.15 : 0.05;
				data.RealHeadTemp -= coolRate + _tempRand.NextDouble () * 0.02;
			}

			// ---------- 工作台温度控制 ----------
			// 工作台热容大，升温比焊头慢，符合物理规律
			double stageDiff = param.StageTemperature - data.RealStageTemp;
			if ( stageDiff > 0 )
			{
				if ( stageDiff > 15 )
					data.RealStageTemp += 0.25 + _tempRand.NextDouble () * 0.08;
				else if ( stageDiff > 8 )
					data.RealStageTemp += 0.12 + _tempRand.NextDouble () * 0.05;
				else if ( stageDiff > 3 )
					data.RealStageTemp += 0.05 + _tempRand.NextDouble () * 0.03;
				else
					data.RealStageTemp += 0.015 + _tempRand.NextDouble () * 0.015;
			}
			else
			{
				double coolRate = Math.Abs (stageDiff) > 8 ? 0.1 : 0.03;
				data.RealStageTemp -= coolRate + _tempRand.NextDouble () * 0.01;
			}
		}

		// ========== 辅助方法：生产阶段温度控制 ==========
		/// <summary>
		/// 生产阶段温度：稳态小幅波动 + 极小概率偶发故障
		/// 正常情况温度在设定值附近轻微抖动，模拟PID调节的动态平衡
		/// 偶尔出现一次温度冲高，模拟传感器干扰、加热模块偶发异常
		/// </summary>
		private void UpdateRunningTemperature ()
		{
			var data = RuntimeDataService.Instance.RunData;
			var param = RuntimeDataService.Instance.CurrentProcessParam;

			// 实际目标温度：取设定值和安全上限里较小的那个
			double targetHead = Math.Min (param.HeadTemperature, HeadTempMaxSafe);
			double targetStage = Math.Min (param.StageTemperature, StageTempMaxSafe);

			// 焊头正常波动：±0.15℃ 随机噪声
			double headNoise = ( _tempRand.NextDouble () - 0.5 ) * 0.3;

			// 0.3%概率触发温度故障：突然升高4~8℃
			if ( _tempRand.NextDouble () < TempFaultProbability )
			{
				headNoise += 4 + _tempRand.NextDouble () * 4;
			}

			data.RealHeadTemp = targetHead + headNoise;

			// 工作台波动更小，因为热容大，温度更稳
			double stageNoise = ( _tempRand.NextDouble () - 0.5 ) * 0.15;
			data.RealStageTemp = targetStage + stageNoise;
		}

		// ========== 辅助方法：生产阶段压力控制 ==========
		/// <summary>
		/// 生产阶段压力：围绕设定值±1.5N随机波动
		/// 超过安全上限就截断，保护芯片
		/// </summary>
		private void UpdateRunningPressure ()
		{
			var data = RuntimeDataService.Instance.RunData;
			var param = RuntimeDataService.Instance.CurrentProcessParam;

			double pressNoise = ( _pressRand.NextDouble () - 0.5 ) * 1.5;
			// 压力不能超过安全硬上限
			data.RealBondPressure = Math.Min (param.BondPressure + pressNoise, BondPressMaxSafe);
		}

		// ========== 报警方法1：温度相对设定值超差 ==========
		/// <summary>
		/// 温度超差报警检测
		/// 【核心修改点】
		/// - 预热阶段：只报警「温度太高」，低温是正常升温过程，不报警
		/// - 运行/暂停阶段：温度偏高、偏低超过阈值都报警，保证工艺稳定
		/// </summary>
		private void CheckTemperatureAlarm ()
		{
			var data = RuntimeDataService.Instance.RunData;
			var param = RuntimeDataService.Instance.CurrentProcessParam;

			// ---------- 焊头温度检测 ----------
			double headDeviation = data.RealHeadTemp - param.HeadTemperature; // 正数=偏高，负数=偏低

			if ( Status == DeviceRunStatus.Preheating )
			{
				// 预热阶段：只有温度偏高超过阈值才报警
				if ( headDeviation > TempAlarmThreshold )
				{
					AlarmService.Instance.TriggerAlarm (
						$"焊头温度超差：当前{data.RealHeadTemp:F1}℃，设定{param.HeadTemperature}℃，偏高超过{TempAlarmThreshold}℃");
				}
			}
			else
			{
				// 运行/暂停阶段：偏高、偏低超过阈值都报警
				if ( Math.Abs (headDeviation) > TempAlarmThreshold )
				{
					AlarmService.Instance.TriggerAlarm (
						$"焊头温度超差：当前{data.RealHeadTemp:F1}℃，设定{param.HeadTemperature}℃，偏差超过{TempAlarmThreshold}℃");
				}
			}

			// ---------- 工作台温度检测 ----------
			double stageDeviation = data.RealStageTemp - param.StageTemperature;

			if ( Status == DeviceRunStatus.Preheating )
			{
				// 预热阶段：只报高温
				if ( stageDeviation > TempAlarmThreshold )
				{
					AlarmService.Instance.TriggerAlarm (
						$"工作台温度超差：当前{data.RealStageTemp:F1}℃，设定{param.StageTemperature}℃，偏高超过{TempAlarmThreshold}℃");
				}
			}
			else
			{
				// 运行阶段：正负都报
				if ( Math.Abs (stageDeviation) > TempAlarmThreshold )
				{
					AlarmService.Instance.TriggerAlarm (
						$"工作台温度超差：当前{data.RealStageTemp:F1}℃，设定{param.StageTemperature}℃，偏差超过{TempAlarmThreshold}℃");
				}
			}
		}

		// ========== 报警方法2：绝对温度硬上限 ==========
		/// <summary>
		/// 绝对温度超安全上限检测
		/// 触发了就返回true，调用方会执行停机
		/// 这是最高级别的保护，任何阶段都生效
		/// </summary>
		private bool CheckAbsoluteTempAlarm ()
		{
			var data = RuntimeDataService.Instance.RunData;
			bool hasAlarm = false;

			if ( data.RealHeadTemp >= HeadTempMaxSafe )
			{
				string msg = $"【严重】焊头超安全上限：当前{data.RealHeadTemp:F1}℃，已触发极限温度保护，最高限制{HeadTempMaxSafe}℃";
				AlarmService.Instance.TriggerAlarm (msg);
				CriticalAlarmMsg = msg;
				HasCriticalAlarm = true;
				hasAlarm = true;
			}
			if ( data.RealStageTemp >= StageTempMaxSafe )
			{
				string msg = $"【严重】工作台超安全上限：当前{data.RealStageTemp:F1}℃，最高限制{StageTempMaxSafe}℃";
				AlarmService.Instance.TriggerAlarm (msg);
				CriticalAlarmMsg = msg;
				HasCriticalAlarm = true;
				hasAlarm = true;
			}
			return hasAlarm;
		}

		// ========== 报警方法3：压力过大 ==========
		/// <summary>
		/// 压力报警检测
		/// 两种报警：
		/// 1. 超过设定值20% → 普通警告
		/// 2. 超过50N硬上限 → 严重报警，有碎芯片风险
		/// </summary>
		private void CheckPressureAlarm ()
		{
			var data = RuntimeDataService.Instance.RunData;
			var param = RuntimeDataService.Instance.CurrentProcessParam;

			// 相对设定值超20%
			if ( data.RealBondPressure > param.BondPressure * ( 1 + PressureOverRatio ) )
			{
				AlarmService.Instance.TriggerAlarm (
					$"固晶压力过大：当前{data.RealBondPressure:F1}N，设定{param.BondPressure}N，超出{PressureOverRatio * 100}%");
			}

			// 绝对硬上限
			if ( data.RealBondPressure >= BondPressMaxSafe )
			{
				string msg = $"【严重】固晶压力超安全上限：当前{data.RealBondPressure:F1}N，极限值{BondPressMaxSafe}N，有芯片碎裂风险";
				AlarmService.Instance.TriggerAlarm (msg);
				CriticalAlarmMsg = msg;
				HasCriticalAlarm = true;
			}
		}

		// ========== 操作方法：暂停 ==========
		/// <summary>
		/// 暂停生产
		/// 只改状态，不清进度，后续可以续跑
		/// 预热和运行阶段都可以暂停
		/// </summary>
		public void PauseAutoRun ()
		{
			if ( Status == DeviceRunStatus.Running || Status == DeviceRunStatus.Preheating )
			{
				Status = DeviceRunStatus.Paused;
				LogService.Instance.AddSystemLog (LogType.ManualOperate, "暂停生产，保留当前进度");
			}
		}

		// ========== 操作方法：停止 ==========
		/// <summary>
		/// 停止生产
		/// 结束当前任务，清零所有进度，下次启动是全新批次
		/// 同时记录停止时已经完成了多少、占比多少，方便追溯
		/// </summary>
		public void StopAutoRun ()
		{
			if ( Status != DeviceRunStatus.Idle && Status != DeviceRunStatus.Stopped )
			{
				// 先保存当前完成数，后面清零就拿不到了
				int finished = FinishedNum;
				double finishRate = 0;
				if ( TargetProductNum > 0 )
					finishRate = Math.Round (( double ) finished / TargetProductNum * 100, 2);

				// 判断是在哪个阶段停的
				string stageText = Status switch
				{
					DeviceRunStatus.Preheating => "预热阶段",
					DeviceRunStatus.Running => "生产阶段",
					DeviceRunStatus.Paused => "暂停状态",
					_ => "运行中"
				};

				// 写停止日志，记录完成情况
				LogService.Instance.AddSystemLog (LogType.ManualOperate,
					$"生产任务终止，{stageText}结束，已完成{finished}颗，完成占比{finishRate}%");

				// 切换状态、清零数据、关气阀
				Status = DeviceRunStatus.Stopped;
				FinishedNum = 0;
				_currentChipElapsedMs = 0;
				IOService.Instance.CloseVacuum ();
				IOService.Instance.CloseNitrogen ();
			}
		}

		/// <summary>
		/// 清空严重报警标志
		/// 界面弹出警告框之后调用，避免重复弹窗
		/// </summary>
		public void ClearCriticalAlarmFlag () => HasCriticalAlarm = false;

		// ========== 计算属性：总体进度 ==========
		/// <summary>
		/// 总体生产进度百分比，0~100
		/// 只有运行和暂停状态有进度，其他状态直接返回0
		/// 计算方式：已完成颗数 + 当前颗的完成比例
		/// </summary>
		public double TotalProgress
		{
			get
			{
				if ( Status != DeviceRunStatus.Running && Status != DeviceRunStatus.Paused )
					return 0;
				if ( TargetProductNum <= 0 ) return 0;

				double done = FinishedNum + ( double ) _currentChipElapsedMs / SingleChipMs;
				return Math.Round (done / TargetProductNum * 100, 1);
			}
		}

		// ========== 计算属性：剩余时间 ==========
		/// <summary>
		/// 预计剩余时间，单位：秒
		/// 按当前节拍估算，仅供参考
		/// </summary>
		public double RemainingSeconds
		{
			get
			{
				if ( Status != DeviceRunStatus.Running && Status != DeviceRunStatus.Paused ) return 0;
				int remain = TargetProductNum - FinishedNum;
				if ( remain <= 0 ) return 0;
				return Math.Round (( remain - 1 ) * 3.0 + ( SingleChipMs - _currentChipElapsedMs ) / 1000.0, 1);
			}
		}

		/// <summary>
		/// 简化判断：设备是不是在运行状态（预热/运行/暂停都算“在任务中”）
		/// 给界面用来判断能不能改参数、显示状态文本
		/// </summary>
		public bool IsRunning => Status == DeviceRunStatus.Running
								|| Status == DeviceRunStatus.Paused
								|| Status == DeviceRunStatus.Preheating;
	}
}