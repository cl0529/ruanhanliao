// 引入系统基础核心命名空间，提供日期时间相关功能
using System;
// 引入集合命名空间，使用List泛型集合存储内存日志列表
using System.Collections.Generic;
// 引入文件操作命名空间，实现日志本地文本文件读写、新增、删除功能
using System.IO;
// 引入数据模型层，调用日志类型枚举、系统日志实体类
using SolderDieBonderControlSystem.Model;

// 项目业务服务层统一命名空间，存放所有功能性服务类
namespace SolderDieBonderControlSystem.Service
{
	/// <summary>
	/// 【系统全局日志统一管理服务类】
	/// 设计模式：单例模式，全局唯一日志管理实例
	/// 核心功能：统一生成系统各类操作日志、内存实时存储日志、自动本地文本持久化保存、一键清空所有日志
	/// 业务作用：全项目所有操作行为统一留痕记录，方便运维排查问题、追溯人员操作、生产流程溯源
	/// 关联依赖：用户权限服务获取当前操作人账号、系统日志实体、日志分类枚举
	/// 调用范围：自动生产服务、报警服务、主界面所有操作、权限登录模块等全业务模块
	/// </summary>
	public class LogService
	{
		/// <summary>
		/// 全局唯一静态只读单例实例
		/// 全局访问入口：LogService.Instance，项目内任意位置均可直接调用日志写入方法
		/// 保证整个项目日志数据统一管理，不会出现多份独立日志数据
		/// </summary>
		public static LogService Instance { get; } = new LogService ();

		/// <summary>
		/// 程序运行时内存中实时存储的所有系统日志集合
		/// 存储特点：程序运行期间常驻内存，界面日志列表直接读取该集合展示
		/// 存储顺序：最新日志置顶展示，符合操作人员查看习惯
		/// </summary>
		public List<SystemLog> SystemLogList { get; set; } = new List<SystemLog> ();

		/// <summary>
		/// 日志自增唯一编号起始变量
		/// 作用：每新增一条日志自动累加，保证每条日志拥有独立不重复ID
		/// 初始值：从1开始依次递增
		/// </summary>
		private long _autoLogId = 1;

		/// <summary>
		/// 日志本地持久化保存文件路径与文件名
		/// 相对路径：程序运行同级目录下生成 SystemRunLog.txt 文本日志文件
		/// 所有运行日志都会自动追加写入该文件，关闭程序后数据不会丢失
		/// </summary>
		private readonly string _logSavePath = "SystemRunLog.txt";

		/// <summary>
		/// 对外公开新增系统日志统一入口方法
		/// 所有业务模块写入日志都必须调用此方法，统一规范日志格式
		/// </summary>
		/// <param name="logType">日志行为分类类型，传入LogType枚举指定类别</param>
		/// <param name="logContent">需要记录的详细操作文字内容</param>
		/// 执行流程：
		/// 1. 自动生成自增日志唯一编号
		/// 2. 自动赋值当前系统精准时间
		/// 3. 自动获取当前登录操作人员账号，无登录则默认匿名用户
		/// 4. 将日志实体插入内存列表顶部，实现最新日志置顶
		/// 5. 自动同步将本条日志追加写入本地txt文件永久保存
		public void AddSystemLog ( LogType logType, string logContent )
		{
			// 实例化一条完整系统日志实体对象，自动填充所有必填字段
			var log = new SystemLog
			{
				// 赋值自增唯一日志编号，赋值完成后编号自动往后累加
				LogId = _autoLogId++,
				// 自动获取当前系统时间作为日志发生时间
				LogTime = DateTime.Now,
				// 赋值外部传入的日志行为分类
				LogType = logType,
				// 赋值外部传入的具体操作描述内容
				LogContent = logContent,
				// 读取全局登录用户信息，存在用户则记录用户名，不存在默认匿名用户
				OperUser = UserAuthService.Instance.CurrentUser?.UserName ?? "匿名用户"
			};
			// 将新日志插入集合最前面，实现界面展示最新日志排在最上方
			SystemLogList.Insert (0, log);
			// 调用私有方法，把本条日志同步保存到本地文本文件
			SaveLogToLocalFile (log);
		}

		/// <summary>
		/// 私有方法：单条日志格式化并追加写入本地文本文件
		/// 内部私有调用，外部无法直接访问，仅新增日志时自动触发
		/// </summary>
		/// <param name="log">已经组装完成的完整日志实体对象</param>
		/// 格式化规则：统一固定排版格式，方便后期打开文件直接查看
		/// 写入方式：追加写入，不会覆盖原有历史日志内容
		private void SaveLogToLocalFile ( SystemLog log )
		{
			// 拼接标准化日志文本格式：时间 + 日志类型 + 操作人 + 操作内容
			string logStr = $"[{log.LogTime:yyyy-MM-dd HH:mm:ss}] 【{log.LogType}】 操作人：{log.OperUser}  内容：{log.LogContent}\r\n";
			// 将拼接好的日志字符串追加写入指定本地日志文件
			File.AppendAllText (_logSavePath, logStr);
		}

		/// <summary>
		/// 一键清空全部日志功能
		/// 调用场景：管理员清理运行日志、定期日志清零、系统维护初始化
		/// 执行动作：
		/// 1. 清空程序内存中所有日志列表数据
		/// 2. 判断本地日志文件是否存在，存在则直接彻底删除文件
		/// 3. 重置日志自增编号为初始值1，清空后重新从1开始计数
		/// </summary>
		public void ClearAllLog ()
		{
			// 清空内存日志集合
			SystemLogList.Clear ();
			// 判断本地日志文件是否存在，存在则删除
			if ( File.Exists (_logSavePath) )
				File.Delete (_logSavePath);
			// 重置日志自增ID计数器
			_autoLogId = 1;
		}
	}
}