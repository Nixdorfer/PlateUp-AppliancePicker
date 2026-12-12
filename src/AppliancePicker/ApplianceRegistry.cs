using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using AppliancePicker.Logic;
using Kitchen;
using KitchenData;
using UnityEngine;

namespace AppliancePicker;

/// <summary>One card in the picker: an appliance blueprint, or a wallpaper / floor roll.</summary>
public sealed class PickerEntry
{
	public int Id;

	public Appliance Appliance;

	public Decor Decor;

	public PickerGroup Group;

	/// <summary>DecorationType name for PickerGroup.Series, else null.</summary>
	public string Series;

	public string CategoryKey => CatalogRules.CategoryKey(Group, Series);

	public bool IsDecor => Decor != null;

	public bool IsFloor => Decor != null && Decor.Type == LayoutMaterialType.Floor;
}

public static class ApplianceRegistry
{
	private static readonly PropertyInfo NameProperty = typeof(UnityEngine.Object).GetProperty("name");

	private static readonly string[] PrefixesToStrip = new string[1] { "Source" };

	private static readonly Regex PrefixPattern = new Regex("^(" + string.Join("|", PrefixesToStrip) + ")\\s*[-–:]\\s*", RegexOptions.IgnoreCase);

	public static readonly HashSet<int> Favourites = new HashSet<int>();

	/// <summary>Visible appliances (junk, unreachable and purely cosmetic ones removed), ordered by asset name.</summary>
	public static List<Appliance> All { get; private set; } = new List<Appliance>();

	/// <summary>Visible wallpapers and floors.</summary>
	public static List<Decor> Decors { get; private set; } = new List<Decor>();

	/// <summary>Every picker card: appliances first, then wallpapers and floors.</summary>
	public static List<PickerEntry> Entries { get; private set; } = new List<PickerEntry>();

	/// <summary>Why appliances were hidden (reason -> asset names), for the self-test and debugging.</summary>
	public static Dictionary<string, List<string>> Hidden { get; private set; } = new Dictionary<string, List<string>>();

	public static bool IsReady { get; private set; } = false;

	/// <summary>Goes up by one with every successful Build (the window rebuilds its cards when it changes).</summary>
	public static int Version { get; private set; }

	private static GameData _builtFrom;

	private static int _builtObjectCount;

	/// <summary>True when the catalog was built from the current game data (it only changes when the game data does).</summary>
	public static bool IsCurrent
	{
		get
		{
			GameData data = GameData.Main;
			return IsReady && data != null && data == _builtFrom && (data.Objects?.Count ?? 0) == _builtObjectCount;
		}
	}

	/// <summary>Builds the catalog unless it is already built from the current game data.</summary>
	public static void EnsureCurrent()
	{
		if (!IsCurrent)
		{
			Build();
		}
	}

	public static string LastError { get; private set; } = "";

	private static readonly Dictionary<int, PickerEntry> _byId = new Dictionary<int, PickerEntry>();

	public static string GetName(Appliance appliance)
	{
		string text = NameProperty?.GetValue(appliance) as string;
		if (string.IsNullOrEmpty(text))
		{
			return "Appliance #" + appliance.ID;
		}
		return PrefixPattern.Replace(text, "");
	}

	public static string AssetName(UnityEngine.Object o)
	{
		return (o == null) ? "" : (NameProperty?.GetValue(o) as string ?? "");
	}

	public static Appliance GetAnyByID(int applianceId)
	{
		if (GameData.Main == null)
		{
			return null;
		}
		GameDataObject value;
		return GameData.Main.Objects.TryGetValue(applianceId, out value) ? (value as Appliance) : null;
	}

	public static PickerEntry GetEntry(int id)
	{
		_byId.TryGetValue(id, out var entry);
		return entry;
	}

	private const string FavouritesKey = "dory.plateup.appliancepicker.favourites";

	private static bool _favouritesLoaded;

	private static readonly Dictionary<(int, Locale), string> _localisedNames = new Dictionary<(int, Locale), string>();

	private static readonly Dictionary<int, string> _searchKeys = new Dictionary<int, string>();

	private static Locale _searchKeysLocale;

	private static Dictionary<int, string> _labels;

	private static Locale _labelsLocale;

	/// <summary>Name as the game itself shows it in the current language (falls back to English, then the asset name).</summary>
	public static string GetDisplayName(Appliance appliance)
	{
		return GetLocalisedName(appliance, Localisation.CurrentLocale);
	}

	public static string GetEnglishName(Appliance appliance)
	{
		return GetLocalisedName(appliance, Locale.English);
	}

	/// <summary>
	/// Card name in the current language. Where the game gives several visible items the same name, a qualifier
	/// (English or asset name) is added so they can be told apart; see NameDisambiguator.
	/// </summary>
	public static string GetDisplayName(PickerEntry entry)
	{
		Locale locale = Localisation.CurrentLocale;
		if (_labels == null || _labelsLocale != locale)
		{
			_labels = NameDisambiguator.Labels(Entries.Select((PickerEntry e) => new NameCandidate
			{
				Id = e.Id,
				Display = GetBaseDisplayName(e),
				English = (e.Decor != null) ? DecorNames.Display(AssetName(e.Decor), e.IsFloor, chinese: false) : GetEnglishName(e.Appliance),
				Asset = (e.Decor != null) ? AssetName(e.Decor) : GetName(e.Appliance)
			}));
			_labelsLocale = locale;
		}
		if (_labels.TryGetValue(entry.Id, out var label))
		{
			return label;
		}
		return GetBaseDisplayName(entry);
	}

	/// <summary>The game's own name in the current language, without the qualifier for duplicate names.</summary>
	public static string GetBaseDisplayName(PickerEntry entry)
	{
		if (entry.Decor != null)
		{
			return DecorNames.Display(AssetName(entry.Decor), entry.IsFloor, L10n.IsChinese);
		}
		return GetDisplayName(entry.Appliance);
	}

	/// <summary>English name from the appliance's own localisation, or null when it has none.</summary>
	public static string RawEnglishName(Appliance appliance)
	{
		try
		{
			return appliance.Info?.Get(Locale.English)?.Name;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static string GetLocalisedName(Appliance appliance, Locale locale)
	{
		if (_localisedNames.TryGetValue((appliance.ID, locale), out var value))
		{
			return value;
		}
		string text = null;
		try
		{
			text = appliance.Info?.Get(locale)?.Name;
		}
		catch (Exception)
		{
		}
		if (string.IsNullOrEmpty(text) && locale != Locale.English)
		{
			text = GetLocalisedName(appliance, Locale.English);
		}
		if (string.IsNullOrEmpty(text))
		{
			text = GetName(appliance);
		}
		text = text.Trim();
		_localisedNames[(appliance.ID, locale)] = text;
		return text;
	}

	/// <summary>
	/// Every space-separated term must appear in the entry's Chinese, English or asset name.
	/// Searching both languages means the names players see in-game always find the entry.
	/// </summary>
	public static bool MatchesSearch(PickerEntry entry, string query)
	{
		if (string.IsNullOrEmpty(query))
		{
			return true;
		}
		if (_searchKeysLocale != Localisation.CurrentLocale)
		{
			_searchKeys.Clear();
			_searchKeysLocale = Localisation.CurrentLocale;
		}
		if (!_searchKeys.TryGetValue(entry.Id, out var key))
		{
			if (entry.Decor != null)
			{
				string asset = AssetName(entry.Decor);
				key = DecorNames.Display(asset, entry.IsFloor, chinese: true) + "\n" + DecorNames.Display(asset, entry.IsFloor, chinese: false) + "\n" + asset;
			}
			else
			{
				Appliance appliance = entry.Appliance;
				key = GetDisplayName(appliance) + "\n" + GetLocalisedName(appliance, Locale.ChineseSimplified) + "\n" + GetEnglishName(appliance) + "\n" + GetName(appliance);
			}
			key = key.ToLowerInvariant().Replace(" ", "");
			_searchKeys[entry.Id] = key;
		}
		foreach (string term in query.ToLowerInvariant().Split(new char[2] { ' ', '　' }, StringSplitOptions.RemoveEmptyEntries))
		{
			if (!key.Contains(term))
			{
				return false;
			}
		}
		return true;
	}

	public static bool IsFavourite(int id)
	{
		LoadFavourites();
		return Favourites.Contains(id);
	}

	public static void ToggleFavourite(int id)
	{
		LoadFavourites();
		if (!Favourites.Remove(id))
		{
			Favourites.Add(id);
		}
		PlayerPrefs.SetString(FavouritesKey, string.Join(",", Favourites.Select((int i) => i.ToString()).ToArray()));
		PlayerPrefs.Save();
	}

	private static void LoadFavourites()
	{
		if (_favouritesLoaded)
		{
			return;
		}
		_favouritesLoaded = true;
		foreach (string part in PlayerPrefs.GetString(FavouritesKey, "").Split(','))
		{
			if (int.TryParse(part, out var id))
			{
				Favourites.Add(id);
			}
		}
	}

	/// <summary>Appliances that can turn up in a normal run: shop blueprints, upgrades, enchantments, card rewards, ingredient crates.</summary>
	public static HashSet<int> BuildReachable(GameData data)
	{
		List<int> roots = new List<int>();
		Dictionary<int, Appliance> byId = new Dictionary<int, Appliance>();
		foreach (Appliance a in data.Get<Appliance>())
		{
			if (a == null)
			{
				continue;
			}
			byId[a.ID] = a;
			if (a.IsPurchasable || a.IsPurchasableAsUpgrade || a.IsAnUpgrade)
			{
				roots.Add(a.ID);
			}
		}
		try
		{
			foreach (UnlockCard card in data.Get<UnlockCard>())
			{
				if (card?.Effects == null)
				{
					continue;
				}
				foreach (UnlockEffect effect in card.Effects)
				{
					if (effect is StartBonusEffect bonus && bonus.Appliance != null)
					{
						roots.Add(bonus.Appliance.ID);
					}
					else if (effect is ShopEffect shop && shop.AddStaple != null)
					{
						roots.Add(shop.AddStaple.ID);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[Dory's Appliance Picker] Card scan failed: " + ex.Message);
		}
		try
		{
			foreach (Item item in data.Get<Item>())
			{
				if (item?.DedicatedProvider != null)
				{
					roots.Add(item.DedicatedProvider.ID);
				}
			}
		}
		catch (Exception ex2)
		{
			Debug.LogWarning("[Dory's Appliance Picker] Item scan failed: " + ex2.Message);
		}
		return CatalogRules.Closure(roots, delegate(int id)
		{
			if (!byId.TryGetValue(id, out var a))
			{
				return null;
			}
			IEnumerable<int> upgrades = (a.Upgrades ?? new List<Appliance>()).Where((Appliance u) => u != null).Select((Appliance u) => u.ID);
			IEnumerable<int> enchantments = (a.Enchantments ?? new List<Appliance>()).Where((Appliance u) => u != null).Select((Appliance u) => u.ID);
			return upgrades.Concat(enchantments).ToList();
		});
	}

	/// <summary>Reads everything the catalog rules need from an appliance.</summary>
	public static ApplianceFacts FactsOf(Appliance a, HashSet<int> reachable)
	{
		ApplianceFacts f = new ApplianceFacts
		{
			Id = a.ID,
			AssetName = AssetName(a),
			EnglishName = RawEnglishName(a) ?? "",
			RuntimeName = a.Name ?? "",
			HasPrefab = a.Prefab != null,
			IsNonInteractive = a.IsNonInteractive,
			PreventSale = a.PreventSale,
			IsPlant = a is Plant,
			Reachable = reachable.Contains(a.ID),
			ProcessCount = a.Processes?.Count ?? 0,
			HasEffectType = a.EffectType != null,
			AppliesEffectsCount = a.AppliesEffects?.Count ?? 0,
			ThemeRequired = a.ThemeRequired.ToString(),
			Layer = a.Layer.ToString()
		};
		long tags = Convert.ToInt64(a.ShoppingTags);
		foreach (ShoppingTags value in Enum.GetValues(typeof(ShoppingTags)))
		{
			long bit = Convert.ToInt64(value);
			if (bit != 0 && (bit & (bit - 1)) == 0 && (tags & bit) != 0)
			{
				f.ShoppingTags.Add(value.ToString());
			}
		}
		if (a.Properties != null)
		{
			foreach (IApplianceProperty property in a.Properties)
			{
				if (property != null)
				{
					f.Properties.Add(property.GetType().Name);
				}
			}
		}
		if (a.GetProperty<CGivesDecoration>(out var decoration))
		{
			foreach (DecorationType type in Enum.GetValues(typeof(DecorationType)))
			{
				if (type == DecorationType.Null)
				{
					continue;
				}
				int value2 = 0;
				try
				{
					value2 = decoration.DecorationValues[type];
				}
				catch (Exception)
				{
				}
				f.Decoration.Add(new KeyValuePair<string, int>(type.ToString(), value2));
			}
		}
		return f;
	}

	public static bool IsDecorVisible(Decor d)
	{
		return d != null && CatalogRules.IsDecorVisible(d.IsAvailable, d.ApplicatorAppliance != null && d.ApplicatorAppliance.Prefab != null, d.Material != null);
	}

	public static void Build()
	{
		IsReady = false;
		_searchKeys.Clear();
		_labels = null;
		LastError = "";
		try
		{
			GameData data = GameData.Main;
			if (data == null)
			{
				LastError = "GameData not loaded";
				return;
			}
			HashSet<int> reachable = BuildReachable(data);
			Dictionary<string, List<string>> hidden = new Dictionary<string, List<string>>();
			List<PickerEntry> entries = new List<PickerEntry>();
			List<Appliance> visible = new List<Appliance>();
			foreach (Appliance a in data.Get<Appliance>().Where((Appliance x) => x != null).OrderBy(GetName))
			{
				ApplianceFacts facts;
				string reason;
				try
				{
					facts = FactsOf(a, reachable);
					reason = CatalogRules.HiddenReason(facts);
				}
				catch (Exception ex)
				{
					facts = null;
					reason = "error: " + ex.GetType().Name;
				}
				if (reason != null)
				{
					if (!hidden.TryGetValue(reason, out var list))
					{
						list = (hidden[reason] = new List<string>());
					}
					list.Add(AssetName(a));
					continue;
				}
				PickerGroup group = CatalogRules.Classify(facts, out var series);
				visible.Add(a);
				entries.Add(new PickerEntry
				{
					Id = a.ID,
					Appliance = a,
					Group = group,
					Series = series
				});
			}
			List<Decor> decors = data.Get<Decor>().Where(IsDecorVisible).OrderBy((Decor d) => d.Type == LayoutMaterialType.Floor).ThenBy((Decor d) => AssetName(d)).ToList();
			foreach (Decor d in decors)
			{
				entries.Add(new PickerEntry
				{
					Id = d.ID,
					Decor = d,
					Group = PickerGroup.Beautify
				});
			}
			All = visible;
			_builtFrom = data;
			_builtObjectCount = data.Objects?.Count ?? 0;
			Decors = decors;
			Entries = entries;
			Hidden = hidden;
			_byId.Clear();
			foreach (PickerEntry entry in entries)
			{
				_byId[entry.Id] = entry;
			}
		}
		catch (Exception ex2)
		{
			LastError = ex2.Message;
			Debug.LogError("[Dory's Appliance Picker] Failed to build the appliance list: " + ex2);
			IsReady = false;
			return;
		}
		IsReady = true;
		Version++;
	}
}
