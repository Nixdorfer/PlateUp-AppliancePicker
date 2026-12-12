using System.Collections.Generic;
using KitchenData;

namespace AppliancePicker;

/// <summary>
/// UI text in the game's current language. English is the source text and the fallback;
/// other languages are looked up by that English text. Appliance names are not translated
/// here: they come from the game's own localised data (see ApplianceRegistry.GetDisplayName).
/// </summary>
public static class L10n
{
	private static readonly Dictionary<string, string> Chinese = new Dictionary<string, string>
	{
		["Dory's Appliance Picker"] = "Dory 家具选择器",
		["View Mode"] = "浏览方式",
		["Default (Categories)"] = "按分类",
		["Alphabetical"] = "按字母",
		["Dev Options"] = "开发选项",
		["Appliance Picker"] = "家具选择器",
		["Number of appliances shown per page in the picker's category lists."] = "分类列表中每页显示的家具数量。",
		["Small (10)"] = "少（10）",
		["Large (15)"] = "多（15）",
		["Whether spawned appliances arrive free, or with their real purchase cost."] = "生成的家具蓝图是免费，还是按原价购买。",
		["Free"] = "免费",
		["Original Price"] = "原价",
		["Appliance Deleter"] = "家具删除器",
		["Disabled"] = "关闭",
		["Enabled"] = "开启",
		["No Refund"] = "不退款",
		["Refund Purchase Cost"] = "退还购买费用",
		["Home = drop a 3x3 clear zone at your position. Delete = remove everything inside it."] = "Home = 在你的位置放置 3×3 清除区域。Delete = 删除区域内的所有家具。",
		["Cooking"] = "烹饪",
		["Plumbing"] = "清洗",
		["Front of House"] = "前厅",
		["Decoration"] = "装饰",
		["Technology"] = "科技",
		["Automation"] = "自动化",
		["Office"] = "办公",
		["Basic"] = "基础",
		["Blueprint Upgrades"] = "蓝图升级",
		["Blueprint Store"] = "蓝图商店",
		["Christmas (Seasonal)"] = "圣诞节（季节）",
		["Halloween (Seasonal)"] = "万圣节（季节）",
		["Special Event"] = "特殊活动",
		["Misc"] = "杂项",
		["Other"] = "其他",
		["Other (A-Z)"] = "其他（非字母）",
		["All"] = "全部",
		["★ Favourites"] = "★ 收藏",
		["Spawn: Free"] = "生成：免费",
		["Spawn: Original Price"] = "生成：原价",
		["Search appliances…"] = "搜索家具（中文或英文名）…",
		["No preview"] = "无预览",
		["Spawned: {0} (free)"] = "已生成：{0}（免费）",
		["Spawned: {0} (price {1})"] = "已生成：{0}（原价 {1}）",
		["Failed to spawn {0}: {1}"] = "生成失败：{0} — {1}",
		["Now spawning for free"] = "已切换为免费生成",
		["Now spawning at original price"] = "已切换为原价生成",
		["Appliance list not loaded yet"] = "家具列表尚未加载",
		["{0} results for \"{1}\""] = "搜索「{1}」：{0} 个结果",
		["Showing {0} / {1} appliances"] = "显示 {0} / {1} 个家具",
		["Click a blueprint to spawn · ☆ favourite · F6 / Esc to close"] = "点击蓝图生成 · ☆ 收藏 · F6 / Esc 关闭"
	};

	/// <summary>True when the game's interface language is Chinese (Simplified or Traditional).</summary>
	public static bool IsChinese
	{
		get
		{
			Locale locale = Localisation.CurrentLocale;
			return locale == Locale.ChineseSimplified || locale == Locale.ChineseTraditional;
		}
	}

	/// <summary>The English text in the game's current language.</summary>
	public static string T(string english)
	{
		if (IsChinese && Chinese.TryGetValue(english, out var value))
		{
			return value;
		}
		return english;
	}

	public static string F(string english, params object[] args)
	{
		return string.Format(T(english), args);
	}
}
