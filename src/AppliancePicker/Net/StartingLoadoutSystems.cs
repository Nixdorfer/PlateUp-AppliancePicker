using System;
using System.Collections.Generic;
using System.Linq;
using Kitchen;
using KitchenData;
using KitchenMods;
using Unity.Entities;
using UnityEngine;

namespace AppliancePicker.Net;

/// <summary>A new kitchen was just created; the starting loadout is due (or done, once Done is set). Never saved.</summary>
public struct SStartingLoadoutState : IComponentData, IModComponent
{
	public bool Done;

	public int Frames;
}

/// <summary>
/// Host: notices the first frame of a brand-new restaurant, the same moment the game hands out the starting
/// items and the booking desk letter (CreateNewKitchen / CreateStartingItems / ProvideStartingEnvelopes in
/// ChangeModeGroup). Loading a saved run is a different scene type (LoadFullAutosave) and the HQ is
/// SceneType.Franchise, so neither gets the loadout.
/// </summary>
[UpdateInGroup(typeof(ChangeModeGroup))]
[UpdateAfter(typeof(CreateNewKitchen))]
public class MarkStartingLoadoutDue : GenericSystemBase, IModSystem
{
	private EntityQuery _state;

	protected override void Initialise()
	{
		base.Initialise();
		RequireSingletonForUpdate<SCreateScene>();
		_state = GetEntityQuery(typeof(SStartingLoadoutState));
	}

	protected override void OnUpdate()
	{
		if (!PickerNet.Simulates(base.World) || GetSingleton<SCreateScene>().Type != SceneType.Kitchen || !Has<CreateNewKitchen.SKitchenFirstFrame>() || !_state.IsEmptyIgnoreFilter)
		{
			return;
		}
		Entity entity = base.EntityManager.CreateEntity(typeof(SStartingLoadoutState), typeof(CDoNotPersist));
		base.EntityManager.SetComponentData(entity, default(SStartingLoadoutState));
	}
}

/// <summary>
/// Host: once the new kitchen's own appliances, parcels and letters exist (so their tiles count as taken), lays
/// out the loadout as free blueprint letters (price 0, like the starting booking desk letter) and wallpaper /
/// floor rolls on the post tiles in front of the restaurant, then marks the state Done for this scene.
/// </summary>
public class ProvideStartingLoadout : GenericSystemBase, IModSystem
{
	/// <summary>Give up waiting for pending appliance creation after this many frames.</summary>
	private const int MaxWaitFrames = 300;

	private EntityQuery _state;

	private EntityQuery _creating;

	protected override void Initialise()
	{
		base.Initialise();
		_state = GetEntityQuery(typeof(SStartingLoadoutState));
		_creating = GetEntityQuery(typeof(CCreateAppliance));
		RequireForUpdate(_state);
	}

	protected override void OnUpdate()
	{
		if (!PickerNet.Simulates(base.World) || !Has<SKitchenMarker>() || !Has<SLayout>())
		{
			return;
		}
		Entity entity = _state.GetSingletonEntity();
		SStartingLoadoutState state = base.EntityManager.GetComponentData<SStartingLoadoutState>(entity);
		if (state.Done)
		{
			return;
		}
		state.Frames++;
		if (!_creating.IsEmptyIgnoreFilter && state.Frames < MaxWaitFrames)
		{
			base.EntityManager.SetComponentData(entity, state);
			return;
		}
		state.Done = true;
		base.EntityManager.SetComponentData(entity, state);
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
		List<KeyValuePair<int, int>> items = StartingLoadout.Local.Items.ToList();
		Dictionary<int, int> provided = new Dictionary<int, int>();
		if (items.Count == 0)
		{
			StartingLoadout.NoteProvided(provided);
			return;
		}
		TilePicker tiles = new TilePicker(GetPostTiles(), GetFallbackTile(), (Vector3 v) => base.TileManager.GetOccupant(v) == default(Entity) && !base.TileManager.GetTile(v).HasFeature);
		foreach (KeyValuePair<int, int> item in items)
		{
			int spawned = 0;
			for (int i = 0; i < item.Value; i++)
			{
				if (!SpawnFree(item.Key, tiles.Next()))
				{
					break;
				}
				spawned++;
			}
			if (spawned > 0)
			{
				provided[item.Key] = spawned;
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

/// <summary>
/// Free tiles for the loadout: the game's post tiles first (in front of the restaurant, or inside with the
/// "letters inside" option), then a block of tiles in front of the door, then the door tile again.
/// </summary>
internal sealed class TilePicker
{
	private readonly List<Vector3> _tiles;

	private readonly Func<Vector3, bool> _isFree;

	private readonly List<Vector3> _overflow = new List<Vector3>();

	private readonly HashSet<Vector2Int> _used = new HashSet<Vector2Int>();

	private readonly Vector3 _fallback;

	private int _next;

	private int _nextOverflow;

	public TilePicker(List<Vector3> tiles, Vector3 fallback, Func<Vector3, bool> isFree)
	{
		_tiles = tiles ?? new List<Vector3>();
		_fallback = fallback;
		_isFree = isFree;
		for (int dz = 0; dz < 4; dz++)
		{
			for (int k = 0; k <= 12; k++)
			{
				int dx = (k % 2 == 0) ? (k / 2) : (-(k + 1) / 2);
				_overflow.Add(fallback + new Vector3(dx, 0f, -dz));
			}
		}
	}

	public Vector3 Next()
	{
		while (_next < _tiles.Count)
		{
			Vector3 tile = _tiles[_next++];
			if (_isFree(tile) && _used.Add(Key(tile)))
			{
				return tile;
			}
		}
		while (_nextOverflow < _overflow.Count)
		{
			Vector3 tile = _overflow[_nextOverflow++];
			if (_used.Add(Key(tile)))
			{
				return tile;
			}
		}
		return _fallback;
	}

	private static Vector2Int Key(Vector3 v)
	{
		return new Vector2Int(Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.z));
	}
}
