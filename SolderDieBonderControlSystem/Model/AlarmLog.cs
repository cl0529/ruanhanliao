// 引入系统基础命名空间
// 作用：提供日期时间、基础数据类型等系统内置功能，是C#实体类必备基础引用
using System;
// 引入项目公共通用层命名空间
// 作用：调用之前定义好的通用枚举类型，此处用到报警等级枚举AlarmLevel
using SolderDieBonderControlSystem.Common;

// 项目数据模型专属命名空间
// 所有存放数据结构、实体模板的类全部统一放在该命名空间下
// 作用：统一管理项目所有数据载体，区分业务逻辑层与数据层代码
namespace SolderDieBonderControlSystem.Model
{
	/// <summary>
	/// 【设备报警日志数据实体类】
	/// 类整体作用：专门用来封装存储设备运行过程中产生的所有报警异常信息
	/// 存储形式：每条报警信息都用该类对象进行封装，统一格式管理
	/// 使用场景：报警列表展示、本地报警日志保存、历史故障查询、故障报表统计
	/// 关联依赖：依赖Common层下的AlarmLevel报警等级枚举
	/// 被调用位置：AlarmService报警管理服务、主界面报警显示区域、日志存储模块
	/// </summary>
	public class AlarmLog
	{
		/// <summary>
		/// 报警唯一流水编号
		/// 数据类型：长整型long，支持海量报警数据编号不重复
		/// 用途：作为单条报警数据的唯一标识，用于删除、查找、定位指定报警记录
		/// 生成规则：系统自动递增生成，无需手动赋值
		/// </summary>
		public long AlarmId { get; set; }

		/// <summary>
		/// 设备报警故障编码
		/// 数据类型：字符串类型，固定格式编码
		/// 用途：硬件厂商定义的标准故障代码，方便快速查阅维修手册、定位硬件故障点位
		/// 示例：ERR001温度超限、ERR002急停触发、ERR003通讯异常
		/// 默认初始值：空字符串，避免程序运行出现空引用报错
		/// </summary>
		public string AlarmCode { get; set; } = string.Empty;

		/// <summary>
		/// 报警中文详细描述信息
		/// 数据类型：字符串类型
		/// 用途：面向操作人员展示通俗易懂的故障文字说明，直观告知异常问题
		/// 示例：焊头实时温度超出安全上限、设备紧急停止按钮被按下、相机连接失败
		/// 默认初始值：空字符串，防止空值报错
		/// </summary>
		public string AlarmMsg { get; set; } = string.Empty;

		/// <summary>
		/// 本条报警对应的严重等级
		/// 数据类型：自定义枚举AlarmLevel，仅能选取规定的三种等级
		/// 可选值：Tip提示级 / Warning警告级 / Fault故障停机级
		/// 业务作用：系统根据该字段自动判断是否停机、是否弹窗强提醒、是否仅日志记录
		/// 数据来源：报警触发时由底层服务自动匹配赋值
		/// </summary>
		public AlarmLevel AlarmLevel { get; set; }

		/// <summary>
		/// 报警异常触发发生的具体时间
		/// 数据类型：系统标准日期时间格式
		/// 用途：精准记录故障出现时刻，用于后期排查设备运行时序问题、统计故障高发时段
		/// 默认初始值：对象创建时自动赋值为当前系统时间，保证每条记录都自带准确时间
		/// </summary>
		public DateTime AlarmTime { get; set; } = DateTime.Now;

		/// <summary>
		/// 报警状态标记：是否已经完成复位清除
		/// 数据类型：布尔类型 true/false
		/// true = 已手动/自动复位，故障解除，设备恢复可用
		/// false = 报警依旧存在，故障未处理，设备处于异常锁定状态
		/// 业务用途：区分活跃未处理报警和历史已解决报警，界面可筛选展示不同状态报警
		/// </summary>
		public bool IsReset { get; set; }
	}
}