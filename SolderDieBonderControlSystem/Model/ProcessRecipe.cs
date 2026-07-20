// 归属项目数据模型层统一命名空间，所有数据实体类集中存放
namespace SolderDieBonderControlSystem.Model
{
	/// <summary>
	/// 【生产工艺配方实体类】
	/// 类核心作用：专门存储固晶机整套生产工艺标准参数配方
	/// 业务含义：不同型号产品对应一套专属加工参数，保存为独立配方文件
	/// 使用场景：新建配方、读取已有配方、加载配方到参数编辑区、批量生产调用标准工艺
	/// 关联调用：RecipeService配方管理服务、主界面工艺参数面板、自动运行生产流程
	/// 数据区分：此类为【人为设定标准参数】，和DeviceRuntimeData实时动态采集数据相互对应比对
	/// </summary>
	public class ProcessRecipe
	{
		/// <summary>
		/// 工艺配方唯一编号
		/// 数据类型：字符串格式自定义编号
		/// 作用：区分不同配方，作为配方查找、删除、修改、调用的唯一标识
		/// 命名习惯：可按产品型号+日期编写，方便现场人员快速区分
		/// </summary>
		public string RecipeId { get; set; }

		/// <summary>
		/// 对应生产产品物料编码
		/// 作用：绑定当前配方适配的产品型号，投料生产时匹配对应配方
		/// 用途：批量生产时根据产品编码自动调取对应整套工艺参数
		/// </summary>
		public string ProductCode { get; set; }

		/// <summary>
		/// 工艺设定焊头目标加热温度
		/// 单位：摄氏度(℃)
		/// 含义：生产工艺要求焊头需要达到的标准温度值
		/// 逻辑关系：系统会自动对比该设定值与RealHeadTemp实时温度，达标后才允许开始生产
		/// </summary>
		public double HeadTemperature { get; set; }

		/// <summary>
		/// 工艺设定工作台目标加热温度
		/// 单位：摄氏度(℃)
		/// 含义：底部产品承载平台预设恒温标准温度
		/// 作用：保证产品底部受热均匀，提升锡膏浸润贴合效果
		/// </summary>
		public double StageTemperature { get; set; }

		/// <summary>
		/// 工艺设定标准固晶压合压力
		/// 单位：牛顿(N)
		/// 含义：焊头下压贴合芯片时设定的标准压力大小
		/// 工艺意义：压力决定芯片贴合牢固程度，不同芯片材质需要设置不同压力值
		/// </summary>
		public double BondPressure { get; set; }

		/// <summary>
		/// 压合完成后保压停留时长
		/// 单位：毫秒(ms)
		/// 含义：焊头下压到位后，保持压力静止不动的持续时间
		/// 作用：让锡膏充分融合固化，减少虚焊、脱焊不良品产生
		/// </summary>
		public int HoldTime { get; set; }

		/// <summary>
		/// 预设画锡移动运行速度
		/// 单位：毫米每秒(mm/s)
		/// 含义：设备执行自动涂锡、走锡轨迹时的运行快慢速度
		/// 调参逻辑：速度越快涂锡效率越高，速度越慢锡膏涂抹越均匀饱满
		/// </summary>
		public double SolderSpeed { get; set; }

		/// <summary>
		/// 锡膏用量控制系数
		/// 无固定物理单位，为程序内部比例调节参数
		/// 作用：用来控制每次涂锡出锡量多少，数值越大出锡量越多
		/// 适配场景：大面积产品加大用量，小型芯片减小用量避免溢锡
		/// </summary>
		public double SolderVolume { get; set; }

		/// <summary>
		/// 生产过程标准氮气通入流量
		/// 单位：升每分钟(L/min)
		/// 含义：涂锡、固晶工序中保护气体预设流动流量
		/// 作用：隔绝空气中氧气，防止高温状态下锡膏快速氧化发黑，保障焊接品质
		/// </summary>
		public double NitrogenFlow { get; set; }
	}
}