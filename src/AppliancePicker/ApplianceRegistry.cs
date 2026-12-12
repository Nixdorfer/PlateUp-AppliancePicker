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

	public static bool IsFavourite(Appliance appliance)
	{
		return Favourites.Contains(appliance.ID);
	}

	public static void ToggleFavourite(Appliance appliance)
	{
		if (!Favourites.Remove(appliance.ID))
		{
			Favourites.Add(appliance.ID);
		}
	}

	public static void Build()
	{
		All.Clear();
		IsReady = false;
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
