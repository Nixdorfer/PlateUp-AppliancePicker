using System;
using System.Collections.Generic;
using System.Linq;
using KitchenData;
using AppliancePicker.Net;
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
		foreach (SidebarCategory category in PickerCategories.Build(includeAllAndFavourites: false))
		{
			List<PickerEntry> list = ApplianceRegistry.Entries.Where((PickerEntry e) => e.CategoryKey == category.Key).ToList();
			if (list.Count > 0)
			{
				AddCategorySubmenu(category.Label, "Cat_" + category.Key.Replace(":", "_") + "_" + keySuffix, list, pageSize);
			}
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
			List<PickerEntry> list = (from e in ApplianceRegistry.Entries
				where FirstLetter(e) >= @from && FirstLetter(e) <= to
				orderby SortName(e)
				select e).ToList();
			if (list.Count != 0)
			{
				AddCategorySubmenu(item, "Range_" + from + to + "_" + keySuffix, list, pageSize, showAssetName: true);
			}
		}
		List<PickerEntry> list2 = (from e in ApplianceRegistry.Entries
			where FirstLetter(e) < 'A' || FirstLetter(e) > 'Z'
			orderby SortName(e)
			select e).ToList();
		if (list2.Count > 0)
		{
			AddCategorySubmenu(L10n.T("0-9 / Symbols"), "AlphaOther_" + keySuffix, list2, pageSize, showAssetName: true);
		}
	}

	/// <summary>Asset name (without "Source - "), which the A–Z view groups by.</summary>
	private static string SortName(PickerEntry entry)
	{
		return (entry.Appliance != null) ? ApplianceRegistry.GetName(entry.Appliance) : ApplianceRegistry.AssetName(entry.Decor);
	}

	private static char FirstLetter(PickerEntry entry)
	{
		string name = SortName(entry);
		if (string.IsNullOrEmpty(name))
		{
			return '\0';
		}
		return char.ToUpperInvariant(name.TrimStart()[0]);
	}

	private static void AddCategorySubmenu(string label, string key, List<PickerEntry> entries, int pageSize, bool showAssetName = false)
	{
		_prefManager.AddSubmenu(label, "AppliancePicker_" + key).AddPageSelector(pageSize);
		foreach (PickerEntry entry in entries)
		{
			_prefManager.StartPagedItem();
			_prefManager.AddButton(ButtonLabel(entry, showAssetName), OnApplianceClicked, closeOnPress: false, entry.Id, 1f, 0f);
			_prefManager.PagedItemDone();
		}
		_prefManager.AddSpacer().SubmenuDone();
	}

	/// <summary>
	/// The in-game name in the current language. In the A–Z view, where lists are grouped by the
	/// asset name's first letter, a translated name also shows that asset name so the grouping makes sense.
	/// </summary>
	private static string ButtonLabel(PickerEntry entry, bool showAssetName)
	{
		string displayName = ApplianceRegistry.GetDisplayName(entry);
		string name = SortName(entry);
		if (!showAssetName || displayName == name)
		{
			return displayName;
		}
		return displayName + " (" + name + ")";
	}

	private static void OnApplianceClicked(int id)
	{
		PickerEntry entry = ApplianceRegistry.GetEntry(id);
		if (entry != null)
		{
			Spawn(entry);
		}
	}

	/// <summary>Spawns the blueprint (or wallpaper / floor) at the local player, free or at its original price; clients ask the host.</summary>
	internal static SpawnService.Outcome Spawn(PickerEntry entry)
	{
		return SpawnService.Spawn(entry, SpawnAtOriginalPrice, out var _);
	}

	/// <summary>Changes the Free / Original Price option (same setting as in Dev Options).</summary>
	internal static void SetSpawnAtOriginalPrice(bool value)
	{
		_prefManager?.Set("spawnAtOriginalPrice", value);
	}
}
