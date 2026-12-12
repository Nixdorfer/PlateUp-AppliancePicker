using System.Reflection;
using AppliancePicker.Net;
using HarmonyLib;
using Kitchen;
using UnityEngine;

namespace AppliancePicker;

[HarmonyPatch(typeof(PlayerView), "Update")]
internal class PlayerUpdatePatch
{
	private static readonly FieldInfo _isMyPlayerField = typeof(PlayerView).GetField("IsMyPlayer", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly FieldInfo _dataField = typeof(PlayerView).GetField("Data", BindingFlags.Instance | BindingFlags.NonPublic);

	public static Vector3 LocalPlayerPosition { get; private set; }

	/// <summary>CPlayer.ID of the local player (sent with requests, so the host spawns at the right player).</summary>
	public static int LocalPlayerId { get; private set; }

	/// <summary>True once a local player has been seen (the picker can spawn).</summary>
	public static bool HasLocalPlayer { get; private set; }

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
		HasLocalPlayer = true;
		if (_dataField != null && _dataField.GetValue(__instance) is PlayerView.ViewData data)
		{
			LocalPlayerId = data.PlayerID;
		}
		ApplianceGUI.EnsureInstance();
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
		if (!Input.GetKeyDown(KeyCode.Delete))
		{
			return;
		}
		if (!NativeMenu.IsDeleterEnabled)
		{
			Debug.Log("[Dory's Appliance Picker] Appliance Deleter is off — enable it in the pause menu under Dev Options first.");
		}
		else if (!TrashZone.IsSet)
		{
			Debug.Log("[Dory's Appliance Picker] Trash zone isn't set yet — press Home while standing at the corner you want first.");
		}
		else if (PickerNet.IsClient)
		{
			if (SpawnService.RequestTrash(TrashZone.Corner, TrashZone.Size, NativeMenu.IsRefundEnabled) == SpawnService.Outcome.NoChannel)
			{
				Debug.Log("[Dory's Appliance Picker] The host doesn't run the same version of this mod, so the trash zone can't be cleared.");
			}
		}
		else
		{
			TrashZone.DeleteRequested = true;
		}
	}
}
