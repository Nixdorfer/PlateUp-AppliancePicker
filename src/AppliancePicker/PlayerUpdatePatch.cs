using System.Reflection;
using HarmonyLib;
using Kitchen;
using UnityEngine;

namespace AppliancePicker;

[HarmonyPatch(typeof(PlayerView), "Update")]
internal class PlayerUpdatePatch
{
	private static ApplianceGUI _gui;

	private static readonly FieldInfo _isMyPlayerField = typeof(PlayerView).GetField("IsMyPlayer", BindingFlags.Instance | BindingFlags.NonPublic);

	public static Vector3 LocalPlayerPosition { get; private set; }

	private static bool IsMyPlayer(PlayerView view)
	{
		return _isMyPlayerField != null && (bool)_isMyPlayerField.GetValue(view);
	}

	[HarmonyPrefix]
	public static void Prefix(PlayerView __instance)
	{
		if (!IsMyPlayer(__instance))
		{
			return;
		}
		LocalPlayerPosition = __instance.transform.position;
		if (_gui == null)
		{
			GameObject gameObject = new GameObject("DorysAppliancePickerGUI");
			Object.DontDestroyOnLoad(gameObject);
			_gui = gameObject.AddComponent<ApplianceGUI>();
		}
		if (!NativeMenu.IsBuilt)
		{
			NativeMenu.Build();
		}
		if (InputBlocker.IsBlocking)
		{
			return;
		}
		if (Input.GetKeyDown(KeyCode.Home))
		{
			if (!NativeMenu.IsDeleterEnabled)
			{
				Debug.Log("[Dory's Appliance Picker] Appliance Deleter is off — enable it in the pause menu under Dev Options first.");
			}
			else
			{
				TrashZone.SetAtPosition(__instance.transform.position);
			}
		}
		if (Input.GetKeyDown(KeyCode.Delete))
		{
			if (!NativeMenu.IsDeleterEnabled)
			{
				Debug.Log("[Dory's Appliance Picker] Appliance Deleter is off — enable it in the pause menu under Dev Options first.");
			}
			else if (!TrashZone.IsSet)
			{
				Debug.Log("[Dory's Appliance Picker] Trash zone isn't set yet — press Home while standing at the corner you want first.");
			}
			else
			{
				TrashZone.DeleteRequested = true;
			}
		}
	}
}
