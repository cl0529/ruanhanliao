// 引入项目数据模型层，调用设备实时运行数据、工艺配方实体类
using SolderDieBonderControlSystem.Model;

// 项目业务服务层统一命名空间，负责整机全局运行数据统一管理
namespace SolderDieBonderControlSystem.Service
{
	/// <summary>
	/// 【设备全局实时运行数据管理服务类】
	/// 设计模式：单例模式，全局唯一运行数据中心
	/// 核心作用：统一存放整机实时采集动态数据、当前正在使用的标准生产工艺参数
	/// 数据定位：全系统所有业务模块读取运行数据、工艺参数的唯一数据源
	/// 业务用途：界面数据显示、自动生产流程参数读取、数据统计清零、配方参数全局赋值
	/// 联动服务：自动生产服务、配方管理服务、主界面UI显示、报警判定逻辑全部依赖此类数据
	/// </summary>
	public class RuntimeDataService
	{
		/// <summary>
		/// 全局唯一静态只读单例实例
		/// 全局统一访问入口：RuntimeDataService.Instance
		/// 保证整机运行数据、工艺参数全局唯一，全项目数据同步一致
		/// </summary>
		public static RuntimeDataService Instance { get; } = new RuntimeDataService ();

		/// <summary>
		/// 设备实时动态采集运行数据
		/// 存储内容：轴坐标位置、实时温度、实时压力、生产统计数量、良率、产能UPH等动态变化数据
		/// 初始化默认值：设备上电初始默认工位坐标与常温环境温度
		/// 读写规则：自动生产逻辑实时刷新，UI界面只读绑定展示
		/// </summary>
		public DeviceRuntimeData RunData { get; set; } = new DeviceRuntimeData
		{
			AxisZPos = 35.0,
			RealHeadTemp = 25.0,
			RealStageTemp = 22.0
		};

		/// <summary>
		/// 系统当前正式生效的全套生产工艺配方参数
		/// 全项目自动生产流程**唯一参数读取来源**
		/// 初始默认加载系统标准通用芯片工艺配方
		/// 赋值方式：手动修改参数 / 调用配方库配方一键载入
		/// 包含参数：料号、设定焊头温度、工作台温度、固晶压力、保压时间、焊接速度、焊锡量、氮气流量
		/// </summary>
		public ProcessRecipe CurrentProcessParam { get; set; } = new ProcessRecipe
		{
			RecipeId = "DEFAULT-STD",
			ProductCode = "STD-CHIP",
			HeadTemperature = 180,
			StageTemperature = 60,
			BondPressure = 25,
			HoldTime = 800,
			SolderSpeed = 18,
			SolderVolume = 0.03,
			NitrogenFlow = 12.5
		};

		/// <summary>
		/// 一键清空重置所有生产统计类数据
		/// 调用时机：开启全新一批次生产任务之前自动调用
		/// 清空字段：总产量、良品数、不良品数、成品良率、小时产能UPH
		/// 作用：清空上一批次生产数据，避免新旧批次统计数据混淆
		/// </summary>
		public void ResetProductData ()
		{
			RunData.TotalProductCount = 0;
			RunData.GoodCount = 0;
			RunData.NgCount = 0;
			RunData.YieldRate = 0;
			RunData.UPH = 0;
		}
	}
}