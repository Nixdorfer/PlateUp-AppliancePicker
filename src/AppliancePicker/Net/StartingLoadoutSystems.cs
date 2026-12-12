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
		Func<Vector3, bool> isFree = (Vector3 v) => base.TileManager.GetOccupant(v) == default(Entity) && !base.TileManager.GetTile(v).HasFeature;
		// The booking desk letter (ProvideStartingEnvelopes, next frame) takes the first free post tile: keep it.
		bool reserveFirst = HasSingleton<SPlayerLevel>() && GetSingleton<SPlayerLevel>().Level >= 1;
		TilePicker<Vector3> tiles = new TilePicker<Vector3>(GetPostTiles(), () => GetPostTiles(force_inside: true), isFree, (Vector3 v) => (Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.z)), reserveFirst);
		int dropped = 0;
		foreach (KeyValuePair<int, int> item in items)
		{
			int spawned = 0;
			for (int i = 0; i < item.Value; i++)
			{
				if (!tiles.TryNext(out var tile))
				{
					dropped += item.Value - i;
					break;
				}
				if (!SpawnFree(item.Key, tile))
				{
					break;
				}
				spawned++;
			}
			if (spawned > 0)
			{
				provided[item.Key] = spawned;
			}
			else if (dropped == 0)
			{
				Debug.LogWarning("[Dory's Appliance Picker] Starting loadout: unknown blueprint " + item.Key + " skipped");
			}
		}
		if (dropped > 0)
		{
			Debug.LogWarning("[Dory's Appliance Picker] Starting loadout: no free tile left, " + dropped + " blueprint(s) not placed");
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
