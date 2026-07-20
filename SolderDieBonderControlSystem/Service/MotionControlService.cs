// 引入异步任务命名空间，支撑轴运动延时模拟、异步回零动作
using System.Threading.Tasks;
// 引入项目公共通用层，调用运动轴类型通用枚举
using SolderDieBonderControlSystem.Common;
// 引入数据模型层，调用日志行为分类枚举
using SolderDieBonderControlSystem.Model;

// 项目业务服务层统一命名空间，存放设备运动控制相关业务服务
namespace SolderDieBonderControlSystem.Service
{
	/// <summary>
	/// 【设备三轴运动控制核心服务类】
	/// 设计模式：单例模式，全局唯一运动控制调度实例
	/// 核心职责：统一管理设备所有运动轴动作，包含整机回零、单轴手动点动、全局急停锁轴
	/// 应用场景：设备开机初始化回零调试、现场手动微调工位位置、异常情况紧急锁止所有运动
	/// 关联依赖：日志服务记录运动操作行为、报警服务推送急停异常提示
	/// 对接方向：后期可直接对接运动控制卡、伺服驱动器通讯协议，替换模拟逻辑为真实运动指令
	/// </summary>
	public class MotionControlService
	{
		/// <summary>
		/// 全局唯一静态只读单例实例
		/// 全局统一调用入口：MotionControlService.Instance
		/// 作用：保证整机运动状态全局唯一，避免多端操控导致运动指令冲突
		/// </summary>
		public static MotionControlService Instance { get; } = new MotionControlService ();

		/// <summary>
		/// 运动控制器当前整体运行状态字符串标识
		/// 外部仅允许读取查看，状态切换由本类内部方法统一管控
		/// 初始默认状态：Idle 空闲待命状态
		/// 常用状态值：Idle空闲、Homing回零中、Running运动中、Stop紧急停止
		/// 用途：界面显示运动状态、运动期间锁定手动操作权限
		/// </summary>
		public string CurrentState { get; private set; } = "Idle";

		/// <summary>
		/// 异步执行所有运动轴自动回归机械原点操作
		/// 调用时机：设备首次上电、断电重启、工位偏移复位初始化
		/// 执行逻辑：异步无阻塞执行，不卡顿UI界面，模拟真实设备回零延时
		/// </summary>
		public async Task AllAxisHomeAsync ()
		{
			// 修改运动状态为正在回零
			CurrentState = "Homing";
			// 写入手动操作类型日志，记录开始回零行为
			LogService.Instance.AddSystemLog (LogType.ManualOperate, "开始执行整机轴回零");

			// 模拟多轴依次回零机械动作耗时 1500毫秒
			await Task.Delay (1500);

			// 回零动作全部完成，恢复为空闲待命状态
			CurrentState = "Idle";
			// 写入回零完成操作日志
			LogService.Instance.AddSystemLog (LogType.ManualOperate, "整机回零完成");
		}

		/// <summary>
		/// 单轴手动点动移动控制方法
		/// 适用场景：设备调试、人工微调物料位置、校正工位偏差
		/// </summary>
		/// <param name="axis">指定需要点动的轴类型，取自通用枚举MotionAxisType</param>
		/// <param name="directionPositive">运动方向标识
		/// true = 正方向移动
		/// false = 负方向移动
		/// </param>
		/// 预留扩展：当前仅保留方法结构，真实项目中可在此编写下发脉冲指令、串口运动指令等底层逻辑
		public void JogMove ( MotionAxisType axis, bool directionPositive )
		{
			// 模拟单轴点动执行逻辑，预留真实设备运动指令下发代码位置
		}

		/// <summary>
		/// 全局一键紧急停止所有运动轴动作
		/// 最高优先级安全动作，优先终止一切正在运行的运动指令
		/// 触发场景：现场发现异常碰撞、人员靠近危险区域、机械卡位故障
		/// </summary>
		public void StopAllMotion ()
		{
			// 强制将运动状态重置为空闲锁定状态
			CurrentState = "Idle";
			// 调用全局报警服务，推送运动急停提示并留存报警记录
			AlarmService.Instance.TriggerAlarm ("运动轴紧急停止，所有轴已切断使能");
		}
	}
}