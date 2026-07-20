// 引入集合与LINQ查询命名空间，实现账号列表快速匹配
using System.Collections.Generic;
using System.Linq;
// 引入数据模型层，调用用户信息实体、角色权限枚举、日志类型
using SolderDieBonderControlSystem.Model;

// 项目业务服务层统一命名空间，实现系统账号登录与全局权限管控
namespace SolderDieBonderControlSystem.Service
{
	/// <summary>
	/// 【系统用户登录认证与权限管理服务类】
	/// 设计模式：单例模式，全局唯一权限控制中心
	/// 核心功能：账号密码登录校验、用户退出登录、分级功能权限判断
	/// 权限体系：操作员/工程师/管理员三级权限逐级开放
	/// 业务作用：控制系统功能按钮禁用启用、限制核心参数修改权限、划分人员操作范围
	/// 联动模块：UI界面按钮权限、配方编辑、视觉标定、数据导出、操作日志记录
	/// </summary>
	public class UserAuthService
	{
		/// <summary>
		/// 全局唯一静态只读单例实例
		/// 统一调用入口：UserAuthService.Instance
		/// 全项目权限判断、登录状态读取统一由此类管控
		/// </summary>
		public static UserAuthService Instance { get; } = new UserAuthService ();

		/// <summary>
		/// 当前系统已登录用户信息
		/// 未登录状态为null，登录成功后赋值对应用户账号、密码、角色
		/// 全局所有业务模块读取当前操作人员身份的唯一来源
		/// </summary>
		public UserInfo CurrentUser { get; set; }

		/// <summary>
		/// 系统内置默认账号信息集合
		/// 预设三套不同权限测试账号，开箱即用无需手动配置
		/// 1. 普通操作员账号：oper / 123
		/// 2. 工艺工程师账号：eng / 456
		/// 3. 超级管理员账号：admin / 888
		/// </summary>
		private readonly List<UserInfo> userList = new List<UserInfo> ()
		{
			new UserInfo{UserName="oper",Password="123",Role=UserRole.Operator},
			new UserInfo{UserName="eng",Password="456",Role=UserRole.Engineer},
			new UserInfo{UserName="admin",Password="888",Role=UserRole.Admin}
		};

		/// <summary>
		/// 账号密码登录校验方法
		/// </summary>
		/// <param name="name">登录用户名</param>
		/// <param name="pwd">登录密码</param>
		/// <returns>登录成功返回true，账号密码错误返回false</returns>
		/// 执行逻辑：
		/// 1. 在内置账号列表中精准匹配用户名+密码
		/// 2. 匹配成功赋值全局当前登录用户
		/// 3. 自动写入用户登录系统日志
		public bool Login ( string name, string pwd )
		{
			var user = userList.FirstOrDefault (m => m.UserName == name && m.Password == pwd);
			if ( user == null ) return false;
			CurrentUser = user;
			LogService.Instance.AddSystemLog (LogType.UserLogin, $"{name} 登录系统成功");
			return true;
		}

		/// <summary>
		/// 退出当前系统登录账号
		/// 执行逻辑：
		/// 1. 写入用户退出登录操作日志
		/// 2. 清空全局登录用户对象，恢复未登录状态
		/// 退出后所有高权限功能自动锁定
		/// </summary>
		public void Logout ()
		{
			if ( CurrentUser != null )
				LogService.Instance.AddSystemLog (LogType.UserLogin, $"{CurrentUser.UserName} 退出登录");
			CurrentUser = null;
		}

		/// <summary>
		/// 判断当前账号是否拥有修改工艺参数权限
		/// 权限规则：
		/// 未登录 / 操作员 → 禁止修改
		/// 工程师 / 管理员 → 允许编辑温度、压力、时长等核心工艺
		/// </summary>
		public bool CanEditParam ()
		{
			if ( CurrentUser == null ) return false;
			return CurrentUser.Role == UserRole.Engineer || CurrentUser.Role == UserRole.Admin;
		}

		/// <summary>
		/// 判断是否拥有视觉标定权限
		/// 权限等同工艺参数修改权限，仅技术及管理账号可操作设备校准
		/// </summary>
		public bool CanVisionSet ()
		{
			return CanEditParam ();
		}

		/// <summary>
		/// 判断是否允许导出生产数据报表
		/// 权限规则：只要完成登录即可导出查看生产报表，无严格权限限制
		/// </summary>
		public bool CanExportDataReport ()
		{
			return CurrentUser != null;
		}
	}
}