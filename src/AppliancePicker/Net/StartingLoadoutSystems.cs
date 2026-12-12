using System;
using System.Collections.Generic;
using System.Linq;
using Kitchen;
using AppliancePicker.Logic;
using KitchenData;
using KitchenMods;
using Unity.Entities;
using UnityEngine;

namespace AppliancePicker.Net;

/// <summary>This restaurant already received its starting loadout. Scene-local, never saved.</summary>
public struct SStartingLoadoutProvided : IComponentData, IModComponent
{
}

/// <summary>
/// Host: hands out the starting loadout in the first frame of a brand-new restaurant, right after the game's own
/// CreateStartingItems (same group, same frame, same way: entities created directly with the EntityManager).
/// So the letters exist before the first night's full autosave is written, and "restart day" / continuing the
/// run from the HQ (both LoadFullAutosave) load them back instead of losing them.
/// Loading a saved run is a different scene type (LoadFullAutosave) and the HQ is SceneType.Franchise, so neither
/// gets the loadout. CreateNewKitchen.SKitchenFirstFrame only lives for that one frame.
/// </summary>
[UpdateInGroup(typeof(ChangeModeGroup))]
[UpdateAfter(typeof(CreateNewKitchen))]
[UpdateAfter(typeof(CreateStartingItems))]
public class ProvideStartingLoadout : GenericSystemBase, IModSystem
{
	/// <summary>Seconds before the loadout toasts appear: the new restaurant is still fading in on its first frame.</summary>
	private const float ToastDelay = 2.5f;

	private EntityQuery _provided;

	protected override void Initialise()
	{
		base.Initialise();
		RequireSingletonForUpdate<SCreateScene>();
		_provided = GetEntityQuery(typeof(SStartingLoadoutProvided));
	}

	protected override void OnUpdate()
	{
		if (!PickerNet.Simulates(base.World) || GetSingleton<SCreateScene>().Type != SceneType.Kitchen || !Has<CreateNewKitchen.SKitchenFirstFrame>() || !Has<SLayout>() || !_provided.IsEmptyIgnoreFilter)
		{
			return;
		}
		base.EntityManager.CreateEntity(typeof(SStartingLoadoutProvided), typeof(CDoNotPersist));
		try
		{
			Provide();
		}
		catch (Exception ex)
		{
			Debug.LogError("[Dory's Appliance Picker] Starting loadout failed: " + ex);
		}
	}

	private void Provide()
	{
		List<KeyValuePair<int, int>> items = StartingLoadout.ToProvide().ToList();
		Dictionary<int, int> provided = new Dictionary<int, int>();
		if (items.Count == 0)
		{
			StartingLoadout.NoteProvided(provided);
			return;
		}
		// One tile per item, at the front door first, then inside (SpawnPlacer). The booking desk letter
		// (ProvideStartingEnvelopes, next frame) takes the first free post tile: keep it.
		bool keepBookingDeskTile = HasSingleton<SPlayerLevel>() && GetSingleton<SPlayerLevel>().Level >= 1;
		List<SpawnPlacer.Spot> spots = SpawnService.Place(base.World, items.Sum((KeyValuePair<int, int> p) => p.Value), Vector3.zero, keepBookingDeskTile);
		int next = 0;
		foreach (KeyValuePair<int, int> item in items)
		{
			List<Placement> kinds = new List<Placement>();
			for (int i = 0; i < item.Value && next < spots.Count; i++)
			{
				SpawnPlacer.Spot spot = spots[next++];
				if (!SpawnFree(item.Key, spot.Position))
				{
					break;
				}
				kinds.Add(spot.Kind);
			}
			if (kinds.Count > 0)
			{
				provided[item.Key] = kinds.Count;
				// One toast per blueprint (×N), shown once the new restaurant has faded in.
				SpawnService.Announce(item.Key, kinds, 0, ToastDelay);
			}
			else
			{
				Debug.LogWarning("[Dory's Appliance Picker] Starting loadout: unknown blueprint " + item.Key + " skipped");
			}
		}
		StartingLoadout.NoteProvided(provided);
		Debug.Log("[Dory's Appliance Picker] Starting loadout: " + provided.Values.Sum() + " free blueprints (" + string.Join(", ", provided.Select((KeyValuePair<int, int> p) => p.Key + "x" + p.Value).ToArray()) + ")");
	}

	/// <summary>A free blueprint letter for an appliance, or a wallpaper / floor roll for a decor.</summary>
	private bool SpawnFree(int id, Vector3 position)
	{
		if (GameData.Main.TryGet<Appliance>(id, out var appliance, warn_if_fail: false) && appliance != null)
		{
			PostHelpers.CreateBlueprintLetter(base.EntityManager, position, appliance.ID, 0f, 0);
			return true;
		}
		if (GameData.Main.TryGet<Decor>(id, out var decor, warn_if_fail: false) && decor != null && decor.ApplicatorAppliance != null)
		{
			SpawnService.SpawnDecor(base.EntityManager, decor, position);
			return true;
		}
		return false;
	}
}
