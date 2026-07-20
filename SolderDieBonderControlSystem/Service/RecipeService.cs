using System.Collections.Generic;
using System.IO;
using System.Text.Json;                    // 替换 Newtonsoft.Json
using SolderDieBonderControlSystem.Model;

namespace SolderDieBonderControlSystem.Service
{
	/// <summary>
	/// 【固晶机生产工艺配方管理服务类】
	/// 设计模式：单例模式，全局唯一配方管理实例
	/// 核心功能：工艺配方本地加载、新增保存、按产品料号精准调取配方
	/// 业务作用：不同型号芯片一键调取对应生产参数，快速换产、统一工艺标准
	/// 存储目录：程序根目录下 Recipes 文件夹内 RecipeData.json 文件
	/// 适用场景：新品配方录入、老产品生产快速调用、车间统一工艺下发
	/// </summary>
	public class RecipeService
	{
		/// <summary>
		/// 全局唯一静态只读单例实例
		/// </summary>
		public static RecipeService Instance { get; } = new RecipeService ();

		/// <summary>
		/// 工艺配方数据本地存储完整路径
		/// </summary>
		private readonly string _recipePath = "Recipes/RecipeData.json";

		/// <summary>
		/// 内存中存放的全部生产工艺配方集合
		/// </summary>
		public List<ProcessRecipe> AllRecipeList { get; set; } = new List<ProcessRecipe> ();

		/// <summary>
		/// 加载本地全部已保存工艺配方
		/// </summary>
		public void LoadAllRecipe ()
		{
			if ( !Directory.Exists ("Recipes") )
				Directory.CreateDirectory ("Recipes");
			if ( !File.Exists (_recipePath) )
				return;

			string json = File.ReadAllText (_recipePath);
			AllRecipeList = JsonSerializer.Deserialize<List<ProcessRecipe>> (json)
							?? new List<ProcessRecipe> ();
		}

		/// <summary>
		/// 新增并保存一条全新生产工艺配方
		/// </summary>
		public void SaveRecipe ( ProcessRecipe recipe )
		{
			AllRecipeList.Add (recipe);
			var options = new JsonSerializerOptions { WriteIndented = true };
			string json = JsonSerializer.Serialize (AllRecipeList, options);
			File.WriteAllText (_recipePath, json);
		}

		/// <summary>
		/// 根据产品物料编码精准匹配调取对应工艺配方
		/// </summary>
		public ProcessRecipe? GetRecipeByProductCode ( string productCode )
		{
			return AllRecipeList.Find (p => p.ProductCode == productCode);
		}
	}
}