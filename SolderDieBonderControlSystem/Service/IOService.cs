// 项目业务服务层统一命名空间，存放所有硬件业务逻辑服务
namespace SolderDieBonderControlSystem.Service
{
	/// <summary>
	/// 【设备IO气路与硬件信号控制服务类】
	/// 设计模式：单例模式，全局唯一硬件IO控制实例
	/// 核心作用：统一管理设备真空吸附、保护氮气两路气路开关状态，同时提供硬件急停信号读取、设备自检功能
	/// 业务用途：自动生产流程调用、手动界面气路操作、整机上电硬件自检、安全急停状态判定
	/// 关联调用：全自动生产服务AutoRunService、主界面手动操作按钮、设备上电初始化流程
	/// </summary>
	public class IOService
	{
		/// <summary>
		/// 全局唯一静态只读单例实例
		/// 访问方式：项目任意位置通过 IOService.Instance 直接调用所有硬件IO相关方法
		/// 设计目的：保证整机气路状态全局统一，不会出现多处状态不一致混乱
		/// </summary>
		public static IOService Instance { get; } = new IOService ();

		/// <summary>
		/// 真空吸附阀当前开启状态
		/// 访问权限：外部仅可读取状态，状态修改只能通过本类公开方法执行
		/// 默认初始化状态：上电默认直接开启真空吸附，满足设备待机取料基础需求
		/// true = 真空吸嘴产生吸力，可吸附固定芯片物料
		/// false = 真空断开，物料自由释放掉落
		/// </summary>
		public bool IsVacuumOpen { get; private set; } = true;

		/// <summary>
		/// 保护氮气阀门当前开启状态
		/// 访问权限：外部仅可读不可直接赋值，统一由内部方法管控切换
		/// 默认初始化状态：设备上电默认开启氮气保护，提前营造无氧工作环境
		/// true = 氮气持续通入工作区域，隔绝空气防氧化
		/// false = 停止通入保护气体
		/// </summary>
		public bool IsNitrogenOpen { get; private set; } = true;

		/// <summary>
		/// 执行开启真空吸附动作
		/// 调用场景：自动流程取料、手动开启吸料功能、生产前准备工序
		/// 执行效果：修改内部状态标记为开启，对接真实硬件后可直接下发IO输出指令
		/// </summary>
		public void OpenVacuum () => IsVacuumOpen = true;

		/// <summary>
		/// 执行关闭真空吸附动作
		/// 调用场景：物料放置完成、产品下料完成、生产结束复位
		/// 执行效果：切断真空吸力，释放当前吸附的物料
		/// </summary>
		public void CloseVacuum () => IsVacuumOpen = false;

		/// <summary>
		/// 执行开启氮气保护气路动作
		/// 调用场景：正式生产开始前、高温加热工序启动前
		/// 工艺作用：在高温涂锡、固晶区域填充氮气，避免锡膏快速氧化发黑影响焊接品质
		/// </summary>
		public void OpenNitrogen () => IsNitrogenOpen = true;

		/// <summary>
		/// 执行关闭氮气通入动作
		/// 调用场景：整批次生产全部结束、设备长时间待机闲置、设备停机维护
		/// 作用：节约氮气耗材，非工作时段停止供气
		/// </summary>
		public void CloseNitrogen () => IsNitrogenOpen = false;

		/// <summary>
		/// 读取设备外部紧急停止按钮硬件信号状态
		/// 模拟实现：当前默认固定返回false，代表急停按钮未被按下
		/// 真实对接硬件后：可读取PLC/IO模块实际电平信号，判断急停是否触发
		/// 返回值说明
		/// true = 急停按钮按下，整机立即切断所有运动与输出，进入紧急停机保护
		/// false = 急停复位松开，设备可正常执行所有动作
		/// 风控用途：全流程最高优先级安全判定信号，优先级高于所有工艺报警
		/// </summary>
		public bool ReadEmergencyStop () => false;

		/// <summary>
		/// 整机IO硬件模块上电自检方法
		/// 调用时机：设备程序启动初始化完成后自动调用执行
		/// 功能作用：依次检测真空阀、氮气阀、急停回路、IO通讯线路是否正常连通
		/// 模拟状态：目前仅预留方法主体，内部暂无具体检测逻辑，后期对接硬件后填充检测代码
		/// 自检结果：可扩展增加自检成功/失败返回值，失败后弹窗提示硬件异常
		/// </summary>
		public void HardwareSelfCheck ()
		{
			// 模拟IO模块自检，预留硬件通讯、端口检测、回路校验业务逻辑编写位置
		}
	}
}