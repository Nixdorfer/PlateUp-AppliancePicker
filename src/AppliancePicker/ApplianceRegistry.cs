using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using KitchenData;
using UnityEngine;

namespace AppliancePicker;

public static class ApplianceRegistry
{
	private static readonly PropertyInfo NameProperty = typeof(UnityEngine.Object).GetProperty("name");

	private static readonly string[] PrefixesToStrip = new string[1] { "Source" };

	private static readonly Regex PrefixPattern = new Regex("^(" + string.Join("|", PrefixesToStrip) + ")\\s*[-–:]\\s*", RegexOptions.IgnoreCase);

	public static readonly HashSet<int> Favourites = new HashSet<int>();

	public static List<Appliance> All { get; private set; } = new List<Appliance>();

	public static bool IsReady { get; private set; } = false;

	public static string LastError { get; private set; } = "";

	public static string GetName(Appliance appliance)
	{
		string text = NameProperty?.GetValue(appliance) as string;
		if (string.IsNullOrEmpty(text))
		{
			return "Appliance #" + appliance.ID;
		}
		return PrefixPattern.Replace(text, "");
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

	private const string FavouritesKey = "dory.plateup.appliancepicker.favourites";

	private static bool _favouritesLoaded;

	private static readonly Dictionary<(int, Locale), string> _localisedNames = new Dictionary<(int, Locale), string>();

	private static readonly Dictionary<int, string> _searchKeys = new Dictionary<int, string>();

	/// <summary>Name as the game itself shows it in the current language (falls back to English, then the asset name).</summary>
	public static string GetDisplayName(Appliance appliance)
	{
		return GetLocalisedName(appliance, Localisation.CurrentLocale);
	}

	public static string GetEnglishName(Appliance appliance)
	{
		return GetLocalisedName(appliance, Locale.English);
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
	/// Every space-separated term must appear in the appliance's Chinese, English or asset name.
	/// Searching both languages means the names players see in-game always find the appliance.
	/// </summary>
	public static bool MatchesSearch(Appliance appliance, string query)
	{
		if (string.IsNullOrEmpty(query))
		{
			return true;
		}
		if (!_searchKeys.TryGetValue(appliance.ID, out var key))
		{
			key = (GetDisplayName(appliance) + "\n" + GetLocalisedName(appliance, Locale.ChineseSimplified) + "\n" + GetEnglishName(appliance) + "\n" + GetName(appliance)).ToLowerInvariant().Replace(" ", "");
			_searchKeys[appliance.ID] = key;
		}
		foreach (string term in query.ToLowerInvariant().Split(new char[2] { ' ', '\u3000' }, StringSplitOptions.RemoveEmptyEntries))
		{
			if (!key.Contains(term))
			{
				return false;
			}
		}
		return true;
	}

	public static bool IsFavourite(Appliance appliance)
	{
		LoadFavourites();
		return Favourites.Contains(appliance.ID);
	}

	public static void ToggleFavourite(Appliance appliance)
	{
		LoadFavourites();
		if (!Favourites.Remove(appliance.ID))
		{
			Favourites.Add(appliance.ID);
		}
		PlayerPrefs.SetString(FavouritesKey, string.Join(",", Favourites.Select((int id) => id.ToString()).ToArray()));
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

	public static void Build()
	{
		All.Clear();
		IsReady = false;
		_searchKeys.Clear();
		LastError = "";
		try
		{
			Dictionary<int, GameDataObject>.ValueCollection values = GameData.Main.Objects.Values;
			All = (from a in values.OfType<Appliance>()
				where !a.PreventSale && !a.IsNonInteractive
				orderby GetName(a)
				select a).ToList();
		}
		catch (Exception ex)
		{
			LastError = ex.Message;
			IsReady = false;
			return;
		}
		IsReady = true;
	}
}
