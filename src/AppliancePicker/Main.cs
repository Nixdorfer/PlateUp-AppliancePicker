using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KitchenMods;

namespace AppliancePicker;

public class Main : IModInitializer
{
	public const string MOD_GUID = "dory.plateup.appliancepicker";

	public const string MOD_NAME = "Dory's Appliance Picker";

	public static bool ShowMenu = false;

	private static List<Assembly> PatchedAssemblies = new List<Assembly>();

	public Main()
	{
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		if (!PatchedAssemblies.Contains(executingAssembly))
		{
			new Harmony("dory.plateup.appliancepicker").PatchAll(executingAssembly);
			PatchedAssemblies.Add(executingAssembly);
		}
	}

	public void PostActivate(Mod mod)
	{
	}

	public void PreInject()
	{
	}

	public void PostInject()
	{
	}
}
