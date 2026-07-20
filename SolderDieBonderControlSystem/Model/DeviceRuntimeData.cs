// 归属项目数据模型层命名空间，统一存放所有数据实体类
namespace SolderDieBonderControlSystem.Model
{
	/// <summary>
	/// 【设备全局实时运行数据实体类】
	/// 核心作用：集中存储设备运行过程中所有实时采集、模拟生成的动态数据
	/// 数据特点：程序运行中数值会实时不断变化，是整个系统数据流转的核心载体
	/// 使用范围：全项目通用，界面刷新、逻辑判断、数据统计、状态监控全部依赖此类
	/// 数据来源：硬件采集数据 + 程序模拟动态数据 + 生产自动统计数据
	/// 关联调用：RuntimeDataService全局数据服务、主界面UI展示、自动生产逻辑、参数比对校验
	/// </summary>
	public class DeviceRuntimeData
	{
		#region 三轴机械运动坐标数据区域
		/// <summary>
		/// X轴实时当前位置坐标
		/// 单位：毫米(mm)
		/// 含义：物料承载平台横向实时所处物理位置数值
		/// 用途：界面位置显示、运动点位对比、视觉定位坐标换算
		/// </summary>
		public double AxisXPos { get; set; }

		/// <summary>
		/// Y轴实时当前位置坐标
		/// 单位：毫米(mm)
		/// 含义：物料承载平台纵向实时所处物理位置数值
		/// 用途：手动微调位置参考、自动工位切换位置记录
		/// </summary>
		public double AxisYPos { get; set; }

		/// <summary>
		/// Z轴焊头实时当前高度坐标
		/// 单位：毫米(mm)
		/// 含义：上方固晶压合焊头实时升降高度位置
		/// 用途：控制下压深度、限位高度判断、保压位置定位
		/// </summary>
		public double AxisZPos { get; set; }
		#endregion

		#region 设备实时温度监测数据区域
		/// <summary>
		/// 固晶焊头实时实际温度
		/// 单位：摄氏度(℃)
		/// 含义：设备上方加热焊头当前真实检测到的温度值
		/// 业务逻辑：设备运行时升温，停机后自动缓慢自然降温
		/// 风控用途：超温报警、温度达到设定值才可开始生产
		/// </summary>
		public double RealHeadTemp { get; set; }

		/// <summary>
		/// 产品工作台实时实际温度
		/// 单位：摄氏度(℃)
		/// 含义：放置产品的底部加热工作台实时检测温度
		/// 作用：保证产品底部恒温环境，提升固晶贴合稳定性
		/// </summary>
		public double RealStageTemp { get; set; }
		#endregion

		#region 实时压合压力数据区域
		/// <summary>
		/// 实时固晶压合压力值
		/// 单位：牛顿(N)
		/// 含义：焊头下压接触产品瞬间实时采集的压力大小
		/// 状态规则：设备未下压生产时数值默认为0，下压过程中实时变化
		/// 管控作用：压力过大压坏芯片、压力过小贴合不牢固，用于工艺闭环控制
		/// </summary>
		public double RealBondPressure { get; set; }
		#endregion

		#region 气路系统实时工况数据区域
		/// <summary>
		/// 真空吸附实时负压数值
		/// 单位：千帕(KPa)
		/// 数值特性：负压为负数，界面展示时统一取绝对值显示
		/// 含义：吸嘴吸附芯片物料时产生的真空吸力大小
		/// 状态规则：真空阀关闭时数值归零，开启后自动浮动变化
		/// </summary>
		public double VacuumValue { get; set; }

		/// <summary>
		/// 保护氮气实时流量数值
		/// 单位：升每分钟(L/min)
		/// 含义：设备工作时通入的保护氮气实时流动速率
		/// 作用：隔绝空气防止锡膏快速氧化，保障焊接品质
		/// 状态规则：氮气阀门关闭流量置零，开启后在设定区间小幅波动
		/// </summary>
		public double NitrogenFlowValue { get; set; }
		#endregion

		#region 全自动生产实时统计数据区域
		/// <summary>
		/// 设备本次启动后累计生产总产品数量
		/// 数据类型：整型整数，统计实际完成产出总数
		/// 统计范围：包含良品与不良品全部产出数量
		/// </summary>
		public int TotalProductCount { get; set; }

		/// <summary>
		/// 生产完成合格良品数量
		/// 含义：经过检测判定贴合合格、可正常入库的产品数量
		/// 用于良率计算、合格产量汇总统计
		/// </summary>
		public int GoodCount { get; set; }

		/// <summary>
		/// 生产产生不良次品数量
		/// 含义：出现偏位、虚焊、压伤、空焊等问题的不合格产品数量
		/// 用于生产异常数据分析、工艺参数优化参考
		/// </summary>
		public int NgCount { get; set; }

		/// <summary>
		/// 实时生产良品率
		/// 单位：百分比(%)
		/// 计算逻辑：良品数 ÷ 总产量 × 100% 自动实时运算更新
		/// 作用：直观展示当前批次生产整体品质水平
		/// </summary>
		public double YieldRate { get; set; }

		/// <summary>
		/// 实时小时产能UPH
		/// 单位：PCS/H 件每小时
		/// 含义：按照当前生产节拍推算出每小时可产出产品数量
		/// 用途：生产效率评估、产线产能预估、生产节拍优化
		/// </summary>
		public double UPH { get; set; }
		#endregion
	}
}