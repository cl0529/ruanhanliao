using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;          // 替换 Newtonsoft.Json
using SolderDieBonderControlSystem.Model;

namespace SolderDieBonderControlSystem.Service
{
	public class ProductionDataService
	{
		public static ProductionDataService Instance { get; } = new ProductionDataService ();
		private readonly string savePath = "ProductionData.json";

		/// <summary>
		/// 内存中所有生产批次记录
		/// </summary>
		public List<ProductionRecord> ProductionList { get; set; } = new List<ProductionRecord> ();

		public ProductionDataService ()
		{
			LoadProductionData ();
		}

		/// <summary>
		/// 保存单条生产批次记录并持久化到本地文件
		/// </summary>
		public void SaveProductionRecord ( ProductionRecord record )
		{
			ProductionList.Add (record);
			SaveAllData ();
		}

		/// <summary>
		/// 将内存数据序列化写入本地JSON文件（使用 System.Text.Json）
		/// </summary>
		private void SaveAllData ()
		{
			var options = new JsonSerializerOptions
			{
				WriteIndented = true,
				// 可选：设置日期格式等（根据您的ProductionRecord属性类型调整）
				// 如果模型中有 DateTime 属性，默认会序列化为 ISO 8601 格式，通常与 Newtonsoft.Json 行为一致
			};
			string json = JsonSerializer.Serialize (ProductionList, options);
			File.WriteAllText (savePath, json);
		}

		/// <summary>
		/// 从本地文件加载历史生产数据（使用 System.Text.Json）
		/// </summary>
		public void LoadProductionData ()
		{
			if ( !File.Exists (savePath) ) return;
			try
			{
				string json = File.ReadAllText (savePath);
				ProductionList = JsonSerializer.Deserialize<List<ProductionRecord>> (json)
								 ?? new List<ProductionRecord> ();
			}
			catch
			{
				ProductionList = new List<ProductionRecord> ();
			}
		}

		/// <summary>
		/// 按日期区间查询（仅匹配日期，忽略时分秒，左闭右开区间）
		/// </summary>
		/// <param name="startDate">起始日期</param>
		/// <param name="endDate">结束日期</param>
		public List<ProductionRecord> GetRecordByDate ( DateTime startDate, DateTime endDate )
		{
			DateTime start = startDate.Date;
			DateTime end = endDate.Date.AddDays (1);

			return ProductionList
				.Where (p => p.EndTime >= start && p.EndTime < end)
				.OrderByDescending (p => p.EndTime)
				.ToList ();
		}

		/// <summary>
		/// 导出生产数据报表为TXT文本
		/// </summary>
		public void ExportReport ( string filePath, List<ProductionRecord> data )
		{
			using StreamWriter sw = new StreamWriter (filePath);
			sw.WriteLine ("========== 软焊料固晶机生产数据报表 ==========");
			sw.WriteLine ($"导出时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
			sw.WriteLine ($"共 {data.Count} 条批次记录");
			sw.WriteLine ("----------------------------------------");

			foreach ( var item in data )
			{
				sw.WriteLine ($"批次号：{item.RecordId}");
				sw.WriteLine ($"产品型号：{item.ProductCode}");
				sw.WriteLine ($"开始时间：{item.StartTime:yyyy-MM-dd HH:mm:ss}");
				sw.WriteLine ($"结束时间：{item.EndTime:yyyy-MM-dd HH:mm:ss}");
				sw.WriteLine ($"总产量：{item.TotalNum} PCS");
				sw.WriteLine ($"良品：{item.GoodNum} PCS  不良：{item.NgNum} PCS");
				sw.WriteLine ($"良率：{item.YieldRate:F2} %");
				sw.WriteLine ($"设定焊头温度：{item.SetHeadTemp:F1}℃");
				sw.WriteLine ($"设定固晶压力：{item.SetBondPress:F1}N");
				sw.WriteLine ($"操作人员：{item.OperateUser}");
				sw.WriteLine ($"备注：{item.Remark}");
				sw.WriteLine ("----------------------------------------");
			}
		}
	}
}