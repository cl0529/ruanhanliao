// 引入数据模型层，调用日志类型枚举完成视觉操作行为记录
using SolderDieBonderControlSystem.Model;

// 项目业务服务层统一命名空间，封装工业视觉相机相关业务逻辑
namespace SolderDieBonderControlSystem.Service
{
	/// <summary>
	/// 【工业相机视觉图像处理服务类】
	/// 设计模式：单例模式，全局唯一视觉调度实例
	/// 核心功能：相机启停连接、实时画面预览、图像抓拍、曝光参数调节、模板匹配视觉定位
	/// 业务用途：芯片物料视觉定位、工位校正、物料有无检测、视觉坐标反馈给运动轴完成精准固晶
	/// 权限控制：仅工程师、管理员账号可操作相机参数与视觉标定功能
	/// 对接方向：可直接集成Halcon、OpenCV、主流工业相机SDK，替换模拟逻辑实现真实视觉检测
	/// </summary>
	public class VisionImageService
	{
		/// <summary>
		/// 全局唯一静态只读单例实例
		/// 全局调用入口：VisionImageService.Instance
		/// 统一管理整机所有视觉相关操作，避免多端调用冲突
		/// </summary>
		public static VisionImageService Instance { get; } = new VisionImageService ();

		/// <summary>
		/// 建立上位机与工业相机硬件通讯连接
		/// 调用时机：系统初始化完成、视觉功能启用前
		/// 执行后自动写入系统信息日志记录连接状态
		/// </summary>
		public void ConnectCamera ()
		{
			LogService.Instance.AddSystemLog (LogType.SystemInfo, "连接工业相机成功");
		}

		/// <summary>
		/// 断开相机硬件通讯连接，释放相机资源
		/// 调用时机：系统退出、视觉功能长期闲置、设备关机前
		/// </summary>
		public void DisConnectCamera ()
		{
			LogService.Instance.AddSystemLog (LogType.SystemInfo, "断开工业相机连接");
		}

		/// <summary>
		/// 开启相机实时数据流，界面显示实时高清画面
		/// 适用场景：人工目视核对物料位置、现场调试对位
		/// </summary>
		public void StartLiveView ()
		{
			LogService.Instance.AddSystemLog (LogType.SystemInfo, "开启相机实时图像预览");
		}

		/// <summary>
		/// 触发相机抓拍单张静态图像
		/// 可用于保存标准模板图、抓取当前物料图像用于分析
		/// </summary>
		public void GrabSingleImage ()
		{
			LogService.Instance.AddSystemLog (LogType.SystemInfo, "相机抓拍当前图像");
		}

		/// <summary>
		/// 动态设置相机曝光参数
		/// </summary>
		/// <param name="expValue">曝光数值，根据现场光线环境调节</param>
		/// 光线偏暗增大曝光值，光线过亮减小曝光值，保证图像清晰度
		/// </summary>
		public void SetExposure ( int expValue )
		{
			LogService.Instance.AddSystemLog (LogType.SystemInfo, $"设置相机曝光值：{expValue}");
		}

		/// <summary>
		/// 执行图像模板匹配算法定位
		/// 核心视觉业务：抓取当前画面与标准模板比对，计算物料偏移坐标
		/// 计算完成后可将偏移量下发至运动控制服务，自动完成位置纠偏
		/// </summary>
		public void MatchTemplatePos ()
		{
			LogService.Instance.AddSystemLog (LogType.SystemInfo, "执行图像模板匹配定位");
		}
	}
}