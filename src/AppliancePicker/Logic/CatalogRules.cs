using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AppliancePicker.Logic;

/// <summary>Sidebar group an entry belongs to. "Series" entries are further split by their decoration series.</summary>
public enum PickerGroup
{
	Ingredients,
	Kitchen,
	Automation,
	Dining,
	Research,
	Series,
	OtherDecor,
	Beautify
}

/// <summary>
/// Plain description of an appliance, filled from the game data (see ApplianceRegistry) or from a JSON dump
/// in the offline tests. Everything is kept as strings and numbers, so the rules below need no game assembly.
/// </summary>
public sealed class ApplianceFacts
{
	public int Id;

	/// <summary>UnityEngine.Object.name of the appliance asset, e.g. "Belt".</summary>
	public string AssetName = "";

	/// <summary>English name from the appliance's localisation (empty when it has none).</summary>
	public string EnglishName = "";

	/// <summary>Appliance.Name after localisation; stays "Appliance" when localising failed.</summary>
	public string RuntimeName = "";

	public bool HasPrefab;

	public bool IsNonInteractive;

	public bool PreventSale;

	public bool IsPlant;

	/// <summary>Can appear as a blueprint in a normal run (see CatalogRules.BlueprintPool).</summary>
	public bool InBlueprintPool;

	/// <summary>Single ShoppingTags flag names, e.g. { "Basic", "Cooking" }. Empty for ShoppingTags.None.</summary>
	public HashSet<string> ShoppingTags = new HashSet<string>();

	/// <summary>Type names of Appliance.Properties, e.g. "CItemHolder".</summary>
	public HashSet<string> Properties = new HashSet<string>();

	public int ProcessCount;

	public bool HasEffectType;

	public int AppliesEffectsCount;

	/// <summary>CGivesDecoration values in DecorationType enum order (without Null), empty when the property is missing.</summary>
	public List<KeyValuePair<string, int>> Decoration = new List<KeyValuePair<string, int>>();

	/// <summary>Appliance.ThemeRequired as written by Enum.ToString(), e.g. "Null" or "Formal".</summary>
	public string ThemeRequired = "Null";

	/// <summary>Appliance.Layer as a string ("Default", "Wall", "Floor", "Ceiling").</summary>
	public string Layer = "Default";
}

/// <summary>What the blueprint-pool rule needs to know about one appliance (see CatalogRules.BlueprintPool).</summary>
public sealed class PoolSource
{
	public int Id;

	public bool IsPurchasable;

	public bool IsPurchasableAsUpgrade;

	/// <summary>Appliance.RestrictedToSeason as Enum.ToString(): "Normal", "Halloween", "Christmas".</summary>
	public string Season = "Normal";

	public List<int> Upgrades = new List<int>();

	public List<int> Enchantments = new List<int>();

	/// <summary>Blueprints this appliance hands out while it stands in the restaurant (StartBonusEffect, CGrantsExtraBlueprint).</summary>
	public List<int> GrantsBlueprints = new List<int>();
}

/// <summary>
/// Which appliances the picker shows and where they go in the sidebar. Pure functions, verified offline
/// against a dump of the game data (tests/OfflineTests).
/// </summary>
public static class CatalogRules
{
	/// <summary>Base-game duplicates and test objects, matched against the asset name.</summary>
	public static readonly Regex JunkName = new Regex("^x\\s|DEBUG|Placeholder|Temporary|Christma[sp] Map|^Shed\\b|Starting|- Old$|Mobile$", RegexOptions.IgnoreCase);

	/// <summary>Components only scenery, tutorial or temporary objects have.</summary>
	public static readonly HashSet<string> JunkProperties = new HashSet<string>
	{
		"CChristmasShedPlaceholder", "CMobileAppliance", "CDestroyApplianceAtNight", "CDestroyApplianceAtDay", "CTriggerTutorial",
		"CTriggerPracticeMode", "CTriggerFullSaveLoad", "CDemoLock", "CImmovable", "CDestroyWhenNotHolding"
	};

	/// <summary>Placement and visual components that do nothing for the restaurant.</summary>
	public static readonly HashSet<string> PassiveProperties = new HashSet<string>
	{
		"CMustHaveWall", "CFixedRotation", "CImmovable", "CDoesNotOccupy", "CStatic", "CHighlyFlammable", "CAllowPlacingOver", "CSnapToTile",
		"CNoAttachedBonuses"
	};

	public static readonly HashSet<string> DecorationTags = new HashSet<string> { "Decoration", "SpecialEvent", "Christmas", "Halloween" };

	public static readonly HashSet<string> ResearchTags = new HashSet<string> { "Office", "BlueprintStore", "BlueprintUpgrader" };

	/// <summary>Item providers that hand out tools or crockery, not food.</summary>
	public static readonly HashSet<string> ContainerProviders = new HashSet<string>
	{
		"Pot Stack", "Wok Stack", "Provider - Mixing Bowls", "Provider - Taco Tray", "Source - Frying Pan", "Source - Sundae Glasses",
		"Source - Tea Cups", "Source - Tea Pots", "Source - Gravy Boats", "Plate Stack", "Serving Board Stack", "Dirty Plate Stack"
	};

	public static readonly HashSet<string> AutomationProperties = new HashSet<string>
	{
		"CConveyPushItems", "CConveyTeleport", "CAutomatedInteractor", "CApplianceDumbWaiter", "CSpawnMobileAppliance", "CApplianceIllusionWall",
		"CPartnerInteractionProxy", "CCreatesTemporaryAppliances"
	};

	public static readonly HashSet<string> DiningProperties = new HashSet<string>
	{
		"CApplianceTable", "CApplianceHostStand", "CApplianceOrderMachine", "CProvidesBuffet", "COrderEncourager", "CFlowerProvider",
		"CAccelerateTimeAfterDuration"
	};

	public static readonly HashSet<string> ResearchProperties = new HashSet<string>
	{
		"CBlueprintStore", "CDeskTarget", "CApplianceDeskIterate", "CCountsAsBlueprintImprover", "CModifyBlueprintStoreAfterDuration",
		"CGrantsExtraBlueprint", "CGrantsShopDiscount", "CRemovesShopBlueprint"
	};

	/// <summary>Hidden reason of appliances that the game never offers as a blueprint.</summary>
	public const string NotInBlueprintPool = "not-in-blueprint-pool";

	/// <summary>Null when the appliance is shown, otherwise a short reason ("no-name", "cosmetic", ...).</summary>
	public static string HiddenReason(ApplianceFacts f)
	{
		if (f == null)
		{
			return "null";
		}
		if (!f.HasPrefab || f.IsNonInteractive || f.PreventSale)
		{
			return "scenery";
		}
		if (f.IsPlant)
		{
			return "plant";
		}
		if (string.IsNullOrWhiteSpace(f.EnglishName) || f.RuntimeName == "Appliance")
		{
			return "no-name";
		}
		if (JunkName.IsMatch(f.AssetName ?? ""))
		{
			return "junk-name";
		}
		if (f.Properties.Overlaps(JunkProperties))
		{
			return "junk-component";
		}
		if (!f.InBlueprintPool)
		{
			return NotInBlueprintPool;
		}
		if (IsPureCosmetic(f))
		{
			return "cosmetic";
		}
		return null;
	}

	public static bool IsVisible(ApplianceFacts f)
	{
		return HiddenReason(f) == null;
	}

	/// <summary>True when the appliance changes anything in a run (process, effect, decoration points, behaviour component).</summary>
	public static bool HasGameplayEffect(ApplianceFacts f)
	{
		if (f.ProcessCount > 0 || f.HasEffectType || f.AppliesEffectsCount > 0)
		{
			return true;
		}
		if (f.Decoration.Any((KeyValuePair<string, int> d) => d.Value > 0))
		{
			return true;
		}
		return f.Properties.Any((string p) => !PassiveProperties.Contains(p));
	}

	/// <summary>
	/// Decoration-tagged items that do nothing at all, e.g. the seasonal event cosmetics. Limited to decoration tags:
	/// a floor protector has no components either but works through its occupancy layer.
	/// Wallpapers and floors are Decor objects, not appliances, so they are never affected.
	/// </summary>
	public static bool IsPureCosmetic(ApplianceFacts f)
	{
		bool decorative = f.ShoppingTags.Count == 0 || f.ShoppingTags.Overlaps(DecorationTags);
		return decorative && !HasGameplayEffect(f);
	}

	/// <summary>The decoration series the item belongs to (its highest CGivesDecoration value, else ThemeRequired), or null.</summary>
	public static string Series(ApplianceFacts f)
	{
		string best = null;
		int bestValue = 0;
		foreach (KeyValuePair<string, int> d in f.Decoration)
		{
			if (d.Key != "Null" && d.Value > bestValue)
			{
				best = d.Key;
				bestValue = d.Value;
			}
		}
		if (best != null)
		{
			return best;
		}
		foreach (string part in (f.ThemeRequired ?? "").Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries))
		{
			string name = part.Trim();
			if (name.Length > 0 && name != "Null")
			{
				return name;
			}
		}
		return null;
	}

	public static PickerGroup Classify(ApplianceFacts f, out string series)
	{
		series = Series(f);
		HashSet<string> tags = f.ShoppingTags;
		if (series != null)
		{
			return PickerGroup.Series;
		}
		if (tags.Overlaps(ResearchTags) || f.Properties.Overlaps(ResearchProperties))
		{
			return PickerGroup.Research;
		}
		if (tags.Overlaps(DecorationTags))
		{
			return PickerGroup.OtherDecor;
		}
		bool cookingOnly = tags.Contains("Cooking") && !tags.Contains("FrontOfHouse");
		bool crateTags = tags.Count == 2 && tags.Contains("Cooking") && tags.Contains("Misc");
		if (f.Properties.Contains("CItemProvider") && cookingOnly && !ContainerProviders.Contains(f.AssetName ?? "") && (crateTags || !f.Properties.Contains("CItemHolder")))
		{
			return PickerGroup.Ingredients;
		}
		if (f.Properties.Overlaps(DiningProperties) || (tags.Contains("FrontOfHouse") && f.Layer != "Floor"))
		{
			return PickerGroup.Dining;
		}
		if (f.ProcessCount > 0)
		{
			return PickerGroup.Kitchen;
		}
		if (f.Properties.Overlaps(AutomationProperties) || tags.Contains("Automation"))
		{
			return PickerGroup.Automation;
		}
		return PickerGroup.Kitchen;
	}

	/// <summary>
	/// Every way the game turns an appliance into a blueprint during a normal run (decompiled 2026-12-12):
	/// <list type="bullet">
	/// <item>Shop: Kitchen.ShopBuilder.CreateShopOptions adds an option for each appliance with
	/// (IsPurchasable || IsPurchasableAsUpgrade) and RestrictedToSeason Normal or the current Seasons.GetSeason().
	/// HandleNewShop, the blueprint desk (DeskIterateBlueprint), extra/starting blueprints and staples
	/// (ShopEffect.AddStaple only tags an existing option, TagStaples) all pick from these options.</item>
	/// <item>Research / enchanting desk: ImproveBlueprintAfterDuration replaces the blueprint in a cabinet with
	/// Upgrades.Random() or Enchantments.Random(), so upgrades and enchantments of pool items are blueprints too.</item>
	/// <item>Granted blueprints (CGrantsExtraBlueprint -> PostHelpers.CreateBlueprintLetter): StartBonusEffect of cards
	/// and of appliances / garden plants (AppliesEffects), CGrantsExtraBlueprint with a fixed ID, the Christmas
	/// conveyor / buffet statuses and the starting Booking Desk envelope (passed in as <paramref name="granted" />).</item>
	/// </list>
	/// Not blueprints, so not in the pool: appliance parcels (dish start providers via Item.DedicatedProvider, required
	/// process appliances, weak variants, starting items, table/sink top-ups in GrantNecessaryAppliances).
	/// Returns appliance ID -> how it gets into the pool ("shop", "upgrade", "enchantment", "granted").
	/// </summary>
	public static Dictionary<int, string> BlueprintPool(IEnumerable<PoolSource> appliances, IEnumerable<int> granted, string currentSeason)
	{
		Dictionary<int, PoolSource> byId = new Dictionary<int, PoolSource>();
		foreach (PoolSource a in appliances)
		{
			if (a != null)
			{
				byId[a.Id] = a;
			}
		}
		Dictionary<int, string> pool = new Dictionary<int, string>();
		Queue<int> queue = new Queue<int>();
		void Add(int id, string how)
		{
			if (id != 0 && byId.ContainsKey(id) && !pool.ContainsKey(id))
			{
				pool[id] = how;
				queue.Enqueue(id);
			}
		}
		foreach (PoolSource a in byId.Values)
		{
			if (InShopOptions(a, currentSeason))
			{
				Add(a.Id, "shop");
			}
		}
		foreach (int id in granted ?? Enumerable.Empty<int>())
		{
			Add(id, "granted");
		}
		while (queue.Count > 0)
		{
			PoolSource a = byId[queue.Dequeue()];
			foreach (int id in a.Upgrades)
			{
				Add(id, "upgrade");
			}
			foreach (int id in a.Enchantments)
			{
				Add(id, "enchantment");
			}
			foreach (int id in a.GrantsBlueprints)
			{
				Add(id, "granted");
			}
		}
		return pool;
	}

	/// <summary>Same test as CreateShopOptions.CreateOptions.</summary>
	public static bool InShopOptions(PoolSource a, string currentSeason)
	{
		if (a == null || !(a.IsPurchasable || a.IsPurchasableAsUpgrade))
		{
			return false;
		}
		string season = string.IsNullOrEmpty(a.Season) ? "Normal" : a.Season;
		return season == "Normal" || season == currentSeason;
	}

	/// <summary>Wallpapers and floors that the shop would deliver (Decor.IsAvailable) and that can actually be drawn.</summary>
	public static bool IsDecorVisible(bool isAvailable, bool hasApplicatorPrefab, bool hasMaterial)
	{
		return isAvailable && hasApplicatorPrefab && hasMaterial;
	}

	/// <summary>Sidebar key of a group: the group name, or "Series:&lt;DecorationType&gt;".</summary>
	public static string CategoryKey(PickerGroup group, string series)
	{
		return group == PickerGroup.Series ? "Series:" + series : group.ToString();
	}
}
