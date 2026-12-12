using System;
using System.Collections.Generic;
using AppliancePicker.Logic;
using Kitchen;
using Kitchen.Layouts;
using KitchenMods;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace AppliancePicker.Net;

/// <summary>
/// Host: where spawned blueprints / decor rolls go, one item per tile, like the game's own deliveries.
/// <list type="number">
/// <item>Door: the game's post tiles (GetPostTiles: the two rows in front of the restaurant, without the door lane
/// and the reroll / practice / nameplate tiles; inside near the players with the "letters inside" option), nearest
/// to the front door first.</item>
/// <item>Inside: free floor inside the restaurant, nearest to the front door first; never on a tile next to a door /
/// hatch (HasFeature), next to a table (like the shop's FindTile) or on the entrance tile, only where the players can
/// reach it from the entrance and never where it would cut off the door, a corridor or a room (FloorGraph).</item>
/// <item>Outside: last resort, the nearest free outdoor tile around the game's own fallback tile, away from the door
/// lane.</item>
/// </list>
/// Without a restaurant door (HQ) the nearest free tile around the player is used. A tile is free when the game's
/// tile manager has no occupant there, it has no wall feature, and no appliance / letter / parcel / decor roll lies
/// on it (scanned directly, so items created earlier in the same frame count too). Methods are called outside the
/// system's update (from the F6 window, the request handler and the starting loadout), so nothing here depends on
/// OnUpdate having run.
/// </summary>
public class SpawnPlacer : GenericSystemBase, IModSystem
{
	public struct Spot
	{
		public Vector3 Position;

		public Placement Kind;
	}

	private const int OutsideRadius = 10;

	private const int PlayerRadius = 8;

	private EntityQuery _items;

	private EntityQuery _tables;

	private EntityQuery _kitchen;

	protected override void Initialise()
	{
		base.Initialise();
		// Everything that physically lies on a tile: appliances (incl. letters, parcels, rolls once created) and
		// entities that are still waiting to be created (CCreateAppliance), not items carried by a player.
		_items = GetEntityQuery(new EntityQueryDesc
		{
			All = new ComponentType[1] { ComponentType.ReadOnly<CPosition>() },
			Any = new ComponentType[2]
			{
				ComponentType.ReadOnly<CAppliance>(),
				ComponentType.ReadOnly<CCreateAppliance>()
			},
			None = new ComponentType[2]
			{
				ComponentType.ReadOnly<CHeldBy>(),
				ComponentType.ReadOnly<CDoesNotOccupy>()
			}
		});
		_tables = GetEntityQuery(new QueryHelper().All(typeof(CApplianceTable), typeof(CPosition)));
		_kitchen = GetEntityQuery(typeof(SKitchenMarker));
	}

	protected override void OnUpdate()
	{
	}

	/// <summary>The host world's placer, or null (client, menu, not created yet).</summary>
	public static SpawnPlacer For(World world)
	{
		if (!PickerNet.Simulates(world))
		{
			return null;
		}
		return world.GetExistingSystem<SpawnPlacer>();
	}

	/// <summary>True in a restaurant with a front door: items go to the door, not to the player.</summary>
	public bool HasDoor => !_kitchen.IsEmptyIgnoreFilter && TryGetSingletonEntity<SLayout>(out var layout) && base.EntityManager.HasComponent<CFrontDoorMarker>(layout);

	/// <summary>Front door (inside tile) or the zero vector.</summary>
	public Vector3 FrontDoor => GetFrontDoor();

	/// <summary>Up to <paramref name="count" /> distinct free tiles (fewer only if nothing at all is left).</summary>
	/// <param name="near">Player position, used when there is no restaurant door.</param>
	/// <param name="keepBookingDeskTile">Leave the post tile the game's Booking Desk letter takes next frame.</param>
	public List<Spot> Plan(int count, Vector3 near, bool keepBookingDeskTile = false)
	{
		List<Spot> spots = new List<Spot>();
		if (count <= 0)
		{
			return spots;
		}
		base.TileManager.InvalidateTileCache();
		HashSet<(int x, int z)> occupied = Occupied(_items);
		bool hasDoor = HasDoor;
		PlacementPlanner planner = null;
		Func<(int x, int z), bool> isFree = (t) => !occupied.Contains(t) && IsFreeTile(t);
		if (hasDoor)
		{
			// Inside the restaurant an item must be reachable and must not cut off the door, a corridor or a room.
			Dictionary<(int x, int z), CLayoutRoomTile> floor = Floor();
			Vector3 door = GetFrontDoor();
			(int x, int z) entrance = PlacementPlanner.Key(door.x, door.z);
			Func<(int x, int z), bool> passable = (t) => floor.ContainsKey(t) && !occupied.Contains(t) && (planner == null || !planner.IsTaken(t));
			Func<(int x, int z), (int x, int z), bool> canStep = (a, b) => floor.TryGetValue(a, out var from) && from.Reachability[b.x - a.x, b.z - a.z];
			Func<(int x, int z), bool> isFreeOutside = isFree;
			// Without usable wall data (should not happen) fall back to the occupancy check alone.
			if (FloorGraph.Reachable(entrance, passable, canStep).Count > 1)
			{
				isFree = (t) => isFreeOutside(t) && (!floor.TryGetValue(t, out var tile) || !LayoutHelpers.IsInside(tile.Type) || FloorGraph.CanTake(entrance, t, passable, canStep));
			}
			else
			{
				Debug.LogWarning("[Dory's Appliance Picker] No walkable floor found from the front door; placing without the reachability check");
			}
		}
		planner = new PlacementPlanner(isFree);
		if (hasDoor)
		{
			AddDoorStages(planner, occupied, keepBookingDeskTile);
		}
		else
		{
			(int x, int z) origin = PlacementPlanner.Key(near.x, near.z);
			planner.Add(Placement.Player, () => PlacementPlanner.Around(origin, PlayerRadius));
		}
		foreach (((int x, int z) tile, Placement kind) in planner.Take(count))
		{
			spots.Add(new Spot
			{
				Position = new Vector3(tile.x, 0f, tile.z),
				Kind = kind
			});
		}
		// Nothing free anywhere (should not happen): stack on the last resort instead of losing the item.
		Vector3 last = hasDoor ? GetFallbackTile() : new Vector3(Mathf.Round(near.x), 0f, Mathf.Round(near.z));
		while (spots.Count < count)
		{
			spots.Add(new Spot
			{
				Position = last,
				Kind = hasDoor ? Placement.Outside : Placement.Player
			});
		}
		return spots;
	}

	/// <summary>Free door-area tiles right now (self-test: how many spawns it takes to overflow inside).</summary>
	public int FreeDoorTiles()
	{
		if (!HasDoor)
		{
			return 0;
		}
		HashSet<(int x, int z)> occupied = Occupied(_items);
		int free = 0;
		HashSet<(int x, int z)> seen = new HashSet<(int x, int z)>();
		foreach (Vector3 tile in GetPostTiles())
		{
			(int x, int z) key = PlacementPlanner.Key(tile.x, tile.z);
			if (seen.Add(key) && !occupied.Contains(key) && IsFreeTile(key))
			{
				free++;
			}
		}
		return free;
	}

	/// <summary>Tiles something lies on (self-test: compare before / after).</summary>
	public HashSet<(int x, int z)> OccupiedTiles()
	{
		return Occupied(_items);
	}

	/// <summary>True when the tile is a floor tile inside the restaurant.</summary>
	public bool IsInsideTile(Vector3 position)
	{
		return LayoutHelpers.IsInside(base.TileManager.GetTile(position).Type);
	}

	private void AddDoorStages(PlacementPlanner planner, HashSet<(int x, int z)> occupied, bool keepBookingDeskTile)
	{
		Vector3 door = GetFrontDoor();
		Vector3 outsideDoor = GetFrontDoor(get_external_tile: true);
		bool lettersInside = Preferences.Get<bool>(Pref.LettersSpawnInside);
		List<Vector3> post = GetPostTiles();
		if (keepBookingDeskTile)
		{
			// Same choice as ProvideStartingEnvelopes.FindTile: the first post tile without an occupant.
			foreach (Vector3 tile in post)
			{
				(int x, int z) key = PlacementPlanner.Key(tile.x, tile.z);
				if (base.TileManager.GetOccupant(tile) == default(Entity) && !occupied.Contains(key))
				{
					planner.Reserve(key);
					break;
				}
			}
		}
		List<(int x, int z)> postKeys = new List<(int x, int z)>(post.Count);
		foreach (Vector3 tile in post)
		{
			postKeys.Add(PlacementPlanner.Key(tile.x, tile.z));
		}
		// With "letters inside" the game's own list is near the players and shuffled: keep its order.
		planner.Add(lettersInside ? Placement.Inside : Placement.Door, () => lettersInside ? postKeys : PlacementPlanner.ByDistance(postKeys, outsideDoor.x, outsideDoor.z));
		planner.Add(Placement.Inside, () => InsideTiles(door));
		planner.Add(Placement.Outside, () => OutsideTiles(door));
	}

	/// <summary>Every tile of the restaurant's rooms (inside, entrance, garden): the walkable graph.</summary>
	private Dictionary<(int x, int z), CLayoutRoomTile> Floor()
	{
		Dictionary<(int x, int z), CLayoutRoomTile> floor = new Dictionary<(int x, int z), CLayoutRoomTile>();
		if (!TryGetSingletonEntity<SLayout>(out var layout) || !base.EntityManager.HasComponent<CLayoutRoomTile>(layout))
		{
			return floor;
		}
		using NativeArray<CLayoutRoomTile> layoutTiles = base.EntityManager.GetBuffer<CLayoutRoomTile>(layout).ToNativeArray(Allocator.Temp);
		foreach (CLayoutRoomTile tile in layoutTiles)
		{
			if (tile.Type != RoomType.NoRoom)
			{
				floor[PlacementPlanner.Key(tile.Position.x, tile.Position.z)] = tile;
			}
		}
		return floor;
	}

	/// <summary>Floor tiles inside the restaurant, nearest to the front door first; not next to a table or a door.</summary>
	private List<(int x, int z)> InsideTiles(Vector3 door)
	{
		HashSet<(int x, int z)> tables = Occupied(_tables);
		(int x, int z) entrance = PlacementPlanner.Key(door.x, door.z);
		List<(int x, int z)> tiles = new List<(int x, int z)>();
		foreach (KeyValuePair<(int x, int z), CLayoutRoomTile> pair in Floor())
		{
			if (!LayoutHelpers.IsInside(pair.Value.Type) || pair.Value.HasFeature)
			{
				continue;
			}
			(int x, int z) key = pair.Key;
			if (key == entrance || tables.Contains((key.x + 1, key.z)) || tables.Contains((key.x - 1, key.z)) || tables.Contains((key.x, key.z + 1)) || tables.Contains((key.x, key.z - 1)))
			{
				continue;
			}
			tiles.Add(key);
		}
		return PlacementPlanner.ByDistance(tiles, door.x, door.z);
	}

	/// <summary>Outdoor tiles around the game's fallback tile, never inside, never in the lane in front of the door.</summary>
	private List<(int x, int z)> OutsideTiles(Vector3 door)
	{
		Vector3 fallback = GetFallbackTile();
		(int x, int z) doorKey = PlacementPlanner.Key(door.x, door.z);
		(int x, int z) reroll = PlacementPlanner.Key(GetRerollTile().x, GetRerollTile().z);
		(int x, int z) practice = PlacementPlanner.Key(GetPracticeTile().x, GetPracticeTile().z);
		(int x, int z) nameplate = PlacementPlanner.Key(GetNameplateTile().x, GetNameplateTile().z);
		List<(int x, int z)> tiles = new List<(int x, int z)>();
		foreach ((int x, int z) key in PlacementPlanner.Around(PlacementPlanner.Key(fallback.x, fallback.z), OutsideRadius))
		{
			bool lane = (key.x == doorKey.x || key.x == doorKey.x + 1) && key.z < doorKey.z && key.z >= doorKey.z - 4;
			if (key.z >= doorKey.z || lane || key == reroll || key == practice || key == nameplate)
			{
				continue;
			}
			if (LayoutHelpers.IsInside(base.TileManager.GetTile(new Vector3(key.x, 0f, key.z)).Type))
			{
				continue;
			}
			tiles.Add(key);
		}
		return tiles;
	}

	private bool IsFreeTile((int x, int z) key)
	{
		Vector3 position = new Vector3(key.x, 0f, key.z);
		return base.TileManager.GetOccupant(position) == default(Entity) && !base.TileManager.GetTile(position).HasFeature;
	}

	private static HashSet<(int x, int z)> Occupied(EntityQuery query)
	{
		HashSet<(int x, int z)> tiles = new HashSet<(int x, int z)>();
		using (NativeArray<CPosition> positions = query.ToComponentDataArray<CPosition>(Allocator.Temp))
		{
			foreach (CPosition position in positions)
			{
				tiles.Add(PlacementPlanner.Key(position.Position.x, position.Position.z));
			}
		}
		return tiles;
	}
}
