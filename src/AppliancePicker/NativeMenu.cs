using System;
using System.Collections.Generic;
using System.Linq;
using KitchenData;
using KitchenLib.Utils;
using PreferenceSystem;

namespace AppliancePicker;

public static class NativeMenu
{
	private const string DeleterEnabledKey = "deleterEnabled";

	private const string RefundEnabledKey = "deleterRefund";

	private const string PageSizeKey = "pickerPageSize";

	private const int PageSizeSmall = 10;

	private const int PageSizeLarge = 15;

	private const string SpawnAtOriginalPriceKey = "spawnAtOriginalPrice";

	private const string ViewModeKey = "pickerViewMode";

	private const string ViewModeDefault = "Default";

	private const string ViewModeAlphabetical = "Alphabetical";

	private static PreferenceSystemManager _prefManager;

	/// <summary>Category order shared by the pause menu and the F6 picker.</summary>
	internal static readonly (ShoppingTags tag, string label)[] Categories = new(ShoppingTags, string)[14]
	{
		(ShoppingTags.Cooking, "Cooking"),
		(ShoppingTags.Plumbing, "Plumbing"),
		(ShoppingTags.FrontOfHouse, "Front of House"),
		(ShoppingTags.Decoration, "Decoration"),
		(ShoppingTags.Technology, "Technology"),
		(ShoppingTags.Automation, "Automation"),
		(ShoppingTags.Office, "Office"),
		(ShoppingTags.Basic, "Basic"),
		(ShoppingTags.BlueprintUpgrader, "Blueprint Upgrades"),
		(ShoppingTags.BlueprintStore, "Blueprint Store"),
		(ShoppingTags.Christmas, "Christmas (Seasonal)"),
		(ShoppingTags.Halloween, "Halloween (Seasonal)"),
		(ShoppingTags.SpecialEvent, "Special Event"),
		(ShoppingTags.Misc, "Misc")
	};

	private static readonly (string label, char from, char to)[] AlphabetRanges = new(string, char, char)[5]
	{
		("A - F", 'A', 'F'),
		("G - M", 'G', 'M'),
		("N - P", 'N', 'P'),
		("Q - S", 'Q', 'S'),
		("T - Z", 'T', 'Z')
	};

	public static bool IsBuilt { get; private set; } = false;

	public static bool IsDeleterEnabled => _prefManager != null && _prefManager.Get<bool>("deleterEnabled");

	public static bool IsRefundEnabled => _prefManager != null && _prefManager.Get<bool>("deleterRefund");

	public static bool SpawnAtOriginalPrice => _prefManager != null && _prefManager.Get<bool>("spawnAtOriginalPrice");

	public static void Build()
	{
		if (IsBuilt)
		{
			return;
		}
		if (!ApplianceRegistry.IsReady)
		{
			ApplianceRegistry.Build();
		}
		if (ApplianceRegistry.IsReady)
		{
			_prefManager = new PreferenceSystemManager("dory.plateup.appliancepicker", L10n.T("Dory's Appliance Picker"));
			_prefManager.AddLabel(L10n.T("Dory's Appliance Picker"));
			_prefManager.AddSubmenu(L10n.T("View Mode"), "AppliancePickerViewMode").AddOption("pickerViewMode", "Default", new string[2] { "Default", "Alphabetical" }, new string[2]
			{
				L10n.T("Default (Categories)"),
				L10n.T("Alphabetical")
			}).AddSpacer()
				.SubmenuDone();
			_prefManager.AddConditionalBlocker(() => _prefManager.Get<string>("pickerViewMode") == "Default");
			BuildPageSizeVariants(BuildAlphabeticalRanges, "Alpha");
			_prefManager.ConditionalBlockerDone();
			_prefManager.AddConditionalBlocker(() => _prefManager.Get<string>("pickerViewMode") == "Alphabetical");
			BuildPageSizeVariants(BuildDefaultCategories, "Tag");
			_prefManager.ConditionalBlockerDone();
			_prefManager.AddSpacer();
			_prefManager.AddSubmenu(L10n.T("Dev Options"), "AppliancePickerDevOptions");
			_prefManager.AddLabel(L10n.T("Appliance Picker"));
			_prefManager.AddInfo(L10n.T("Number of appliances shown per page in the picker's category lists."));
			_prefManager.AddOption("pickerPageSize", 10, new int[2] { 10, 15 }, new string[2]
			{
				L10n.T("Small (10)"),
				L10n.T("Large (15)")
			});
			_prefManager.AddInfo(L10n.T("Whether spawned appliances arrive free, or with their real purchase cost."));
			_prefManager.AddOption("spawnAtOriginalPrice", initialValue: false, new bool[2] { false, true }, new string[2]
			{
				L10n.T("Free"),
				L10n.T("Original Price")
			});
			_prefManager.AddSpacer();
			_prefManager.AddLabel(L10n.T("Appliance Deleter"));
			_prefManager.AddOption("deleterEnabled", initialValue: false, new bool[2] { false, true }, new string[2]
			{
				L10n.T("Disabled"),
				L10n.T("Enabled")
			});
			_prefManager.AddOption("deleterRefund", initialValue: true, new bool[2] { false, true }, new string[2]
			{
				L10n.T("No Refund"),
				L10n.T("Refund Purchase Cost")
			});
			_prefManager.AddInfo(L10n.T("Home = drop a 3x3 clear zone at your position. Delete = remove everything inside it."));
			_prefManager.AddSpacer();
			_prefManager.SubmenuDone();
			_prefManager.RegisterMenu(PreferenceSystemManager.MenuType.PauseMenu);
			IsBuilt = true;
		}
	}

	private static void BuildPageSizeVariants(Action<int, string> builder, string keySuffix)
	{
		_prefManager.AddConditionalBlocker(() => _prefManager.Get<int>("pickerPageSize") == 10);
		builder(15, keySuffix + "_15");
		_prefManager.ConditionalBlockerDone();
		_prefManager.AddConditionalBlocker(() => _prefManager.Get<int>("pickerPageSize") == 15);
		builder(10, keySuffix + "_10");
		_prefManager.ConditionalBlockerDone();
	}

	private static void BuildDefaultCategories(int pageSize, string keySuffix)
	{
		HashSet<Appliance> placed = new HashSet<Appliance>();
		(ShoppingTags, string)[] categories = Categories;
		for (int i = 0; i < categories.Length; i++)
		{
			(ShoppingTags, string) tuple = categories[i];
			ShoppingTags tag = tuple.Item1;
			string item = tuple.Item2;
			List<Appliance> list = (from a in ApplianceRegistry.All
				where (a.ShoppingTags & tag) != 0
				orderby ApplianceRegistry.GetName(a)
				select a).ToList();
			if (list.Count == 0)
			{
				continue;
			}
			foreach (Appliance item2 in list)
			{
				placed.Add(item2);
			}
			AddCategorySubmenu(L10n.T(item), "Tag_" + tag.ToString() + "_" + keySuffix, list, pageSize);
		}
		List<Appliance> list2 = (from a in ApplianceRegistry.All
			where !placed.Contains(a)
			orderby ApplianceRegistry.GetName(a)
			select a).ToList();
		if (list2.Count > 0)
		{
			AddCategorySubmenu(L10n.T("Other"), "Uncategorised_" + keySuffix, list2, pageSize);
		}
	}

	private static void BuildAlphabeticalRanges(int pageSize, string keySuffix)
	{
		(string, char, char)[] alphabetRanges = AlphabetRanges;
		for (int i = 0; i < alphabetRanges.Length; i++)
		{
			(string, char, char) tuple = alphabetRanges[i];
			string item = tuple.Item1;
			char from = tuple.Item2;
			char to = tuple.Item3;
			List<Appliance> list = (from a in ApplianceRegistry.All
				where FirstLetter(a) >= @from && FirstLetter(a) <= to
				orderby ApplianceRegistry.GetName(a)
				select a).ToList();
			if (list.Count != 0)
			{
				AddCategorySubmenu(item, "Range_" + from + to + "_" + keySuffix, list, pageSize, showAssetName: true);
			}
		}
		List<Appliance> list2 = (from a in ApplianceRegistry.All
			where FirstLetter(a) < 'A' || FirstLetter(a) > 'Z'
			orderby ApplianceRegistry.GetName(a)
			select a).ToList();
		if (list2.Count > 0)
		{
			AddCategorySubmenu(L10n.T("Other (A-Z)"), "AlphaOther_" + keySuffix, list2, pageSize, showAssetName: true);
		}
	}

	private static char FirstLetter(Appliance appliance)
	{
		string name = ApplianceRegistry.GetName(appliance);
		if (string.IsNullOrEmpty(name))
		{
			return '\0';
		}
		return char.ToUpperInvariant(name.TrimStart()[0]);
	}

	private static void AddCategorySubmenu(string label, string key, List<Appliance> appliances, int pageSize, bool showAssetName = false)
	{
		_prefManager.AddSubmenu(label, "AppliancePicker_" + key).AddPageSelector(pageSize);
		foreach (Appliance appliance in appliances)
		{
			_prefManager.StartPagedItem();
			_prefManager.AddButton(ButtonLabel(appliance, showAssetName), OnApplianceClicked, closeOnPress: false, appliance.ID, 1f, 0f);
			_prefManager.PagedItemDone();
		}
		_prefManager.AddSpacer().SubmenuDone();
	}

	/// <summary>
	/// The in-game name in the current language. In the A–Z view, where lists are grouped by the
	/// asset name's first letter, a translated name also shows that asset name so the grouping makes sense.
	/// </summary>
	private static string ButtonLabel(Appliance appliance, bool showAssetName)
	{
		string displayName = ApplianceRegistry.GetDisplayName(appliance);
		string name = ApplianceRegistry.GetName(appliance);
		if (!showAssetName || displayName == name)
		{
			return displayName;
		}
		return displayName + " (" + name + ")";
	}

	private static void OnApplianceClicked(int applianceId)
	{
		Appliance appliance = ApplianceRegistry.All.FirstOrDefault((Appliance a) => a.ID == applianceId);
		if (appliance != null)
		{
			Spawn(appliance);
		}
	}

	/// <summary>Spawns the appliance's blueprint at the local player, free or at its original price.</summary>
	internal static void Spawn(Appliance appliance)
	{
		float priceModifier = (SpawnAtOriginalPrice ? 1f : 0f);
		int forcePrice = (SpawnAtOriginalPrice ? appliance.PurchaseCost : 0);
		SpawnUtils.SpawnApplianceBlueprintAtPosition(appliance.ID, PlayerUpdatePatch.LocalPlayerPosition, priceModifier, forcePrice);
	}

	/// <summary>Changes the Free / Original Price option (same setting as in Dev Options).</summary>
	internal static void SetSpawnAtOriginalPrice(bool value)
	{
		_prefManager?.Set("spawnAtOriginalPrice", value);
	}
}
