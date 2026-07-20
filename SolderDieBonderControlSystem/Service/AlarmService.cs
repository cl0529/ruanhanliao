// 引入系统集合类命名空间
// 作用：使用List泛型列表容器，用来批量存储多条报警信息
using System.Collections.Generic;
// 引入项目数据模型层命名空间
// 作用：调用日志类型枚举LogType，用于写入报警相关系统操作日志
using SolderDieBonderControlSystem.Model;

// 项目业务服务层统一命名空间
// 所有实现具体功能逻辑、业务处理的服务类全部存放于此层级
namespace SolderDieBonderControlSystem.Service
{
	/// <summary>
	/// 【设备报警统一管理服务类】
	/// 设计模式：单例模式，全局项目内仅有唯一一个报警管理实例
	/// 核心功能：统一管理设备所有故障报警信息、新增报警提示、批量清除复位报警
	/// 业务作用：集中管控整机异常状态，配合设备状态完成停机保护、日志记录
	/// 关联依赖：依赖日志服务LogService完成报警行为留痕记录
	/// 调用位置：硬件检测逻辑、温度压力超限判断、IO异常检测、主界面复位按钮
	/// </summary>
	public class AlarmService
	{
		/// <summary>
		/// 全局唯一静态只读实例
		/// 单例核心写法：程序全局只能创建这一个AlarmService对象
		/// 访问方式：项目任意位置直接通过 AlarmService.Instance 调用本类所有方法
		/// 作用：保证全项目报警数据统一管理，不会出现多份独立报警列表数据混乱
		/// </summary>
		public static AlarmService Instance { get; } = new AlarmService ();

		/// <summary>
		/// 设备当前正在生效未处理的活跃报警集合
		/// 访问权限：内部可修改，外部其他类只能读取查看，不能直接随意增删
		/// 存储内容：存放所有已经触发、还没有执行复位清除的故障报警文字信息
		/// 业务意义：只要该列表数量大于0，代表设备存在故障异常，可用来判断是否禁止自动运行
		/// </summary>
		public List<string> ActiveAlarms { get; private set; } = new List<string> ();

		/// <summary>
		/// 对外公开触发新设备报警的统一入口方法
		/// </summary>
		/// <param name="alarmMsg">需要弹出记录的报警中文提示文字</param>
		/// 执行逻辑：先判断当前报警列表里是否已经存在相同报警内容
		/// 防重复机制：同一条故障反复触发时，不会重复添加多条相同报警，避免列表冗余刷屏
		public void TriggerAlarm ( string alarmMsg )
		{
			// 判断当前活跃报警列表中是否已经存在本条报警信息
			if ( !ActiveAlarms.Contains (alarmMsg) )
			{
				// 不存在则把新报警信息加入活跃报警列表
				ActiveAlarms.Add (alarmMsg);
				// 调用全局日志服务，自动写入一条报警类型系统日志，永久留存故障记录
				LogService.Instance.AddSystemLog (LogType.Alarm, $"【报警触发】{alarmMsg}");
			}
		}

		/// <summary>
		/// 一键批量复位清除所有现存活跃报警
		/// 调用场景：操作人员点击界面【报警复位】按钮时执行
		/// </summary>
		public void ResetAllAlarm ()
		{
			// 先做判断：如果当前没有任何活跃报警，直接结束方法，不执行多余操作
			if ( ActiveAlarms.Count == 0 ) return;

			// 写入手动复位操作日志，记录本次清除报警的数量，方便后期追溯操作行为
			LogService.Instance.AddSystemLog (LogType.ManualOperate,
				$"报警复位，共清除 {ActiveAlarms.Count} 条活跃报警");

			// 清空整个活跃报警列表，所有故障状态全部解除
			ActiveAlarms.Clear ();
		}
	}
}