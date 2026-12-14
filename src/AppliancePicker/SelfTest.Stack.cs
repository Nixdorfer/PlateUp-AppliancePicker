using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AppliancePicker.Logic;
using AppliancePicker.Net;
using HarmonyLib;
using Kitchen;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace AppliancePicker;

/// <summary>
/// Self-test of the final placement fallback: more blueprints than the door area and the free floor inside can take
/// are stacked on the post rows in front of the door (lowest stack first), none is lost, and a player picks a stack
/// up one item at a time with the real keyboard. --apcn-selftest-stack-only runs just this part.
/// </summary>
public partial class SelfTest
{
	private static bool StackOnly => Environment.GetCommandLineArgs().Contains("--apcn-selftest-stack-only");

	private IEnumerator StackOnlyRun()
	{
		if (Environment.GetCommandLineArgs().Contains("--apcn-selftest-startrun"))
		{
			yield return StartRun();
		}
		float deadline = Time.realtimeSinceStartup + 600f;
		while (Time.realtimeSinceStartup < deadline && !InRestaurant(out _))
		{
			yield return new WaitForSecondsRealtime(1f);
		}
		yield return new WaitForSecondsRealtime(5f);
		ApplianceRegistry.Build();
		if (!NativeMenu.IsBuilt)
		{
			NativeMenu.Build();
		}
		yield return StackChecks();
	}

	/// <summary>Stack checks with the game's "letters spawn inside" option off (in memory), then a plan with it on.</summary>
	private IEnumerator StackChecks()
	{
		World world = World.DefaultGameObjectInjectionWorld;
		SpawnPlacer placer = SpawnPlacer.For(world);
		PickerEntry hob = Find("Hob");
		if (placer == null || hob == null || !InRestaurant(out _) || !placer.HasDoor)
		{
			Check("stack: restaurant with a front door, placer and Hob available", ok: false, "placer " + (placer != null) + ", hob " + (hob != null));
			yield break;
		}
		bool inside = Preferences.Get<bool>(Pref.LettersSpawnInside);
		bool overridden = inside && SetLettersInside(value: false);
		try
		{
			yield return StackChecksCore(placer, hob);
		}
		finally
		{
			if (overridden)
			{
				SetLettersInside(value: true);
			}
		}
		bool insideNow = Preferences.Get<bool>(Pref.LettersSpawnInside);
		bool on = !insideNow && SetLettersInside(value: true);
		if (insideNow || on)
		{
			try
			{
				Step("stack: plan with letters inside", delegate
				{
					List<SpawnPlacer.Spot> dry = placer.Plan(1000, PlayerUpdatePatch.LocalPlayerPosition);
					int capacity = dry.Count((SpawnPlacer.Spot s) => s.Kind != Placement.Stacked);
					List<SpawnPlacer.Spot> plan = placer.Plan(capacity + 40, PlayerUpdatePatch.LocalPlayerPosition);
					HashSet<(int x, int z)> rows = FrontRowSet(placer);
					List<SpawnPlacer.Spot> stacked = plan.Where((SpawnPlacer.Spot s) => s.Kind == Placement.Stacked).ToList();
					Info("stack (letters inside): " + string.Join(", ", PlacementPlanner.Summarise(plan.Select((SpawnPlacer.Spot s) => s.Kind)).Select(((Placement kind, int count) p) => p.kind + " " + p.count).ToArray()));
					Check("stack (letters inside): " + (capacity + 40) + " planned, none lost, the last 40 stacked", plan.Count == capacity + 40 && stacked.Count == 40 && plan.Skip(capacity).All((SpawnPlacer.Spot s) => s.Kind == Placement.Stacked), plan.Count + " planned, " + stacked.Count + " stacked");
					Check("stack (letters inside): stacks still go to the post rows in front of the door", stacked.Count > 0 && stacked.All((SpawnPlacer.Spot s) => rows.Contains(TileOf(s.Position))), string.Join(" ", stacked.Select((SpawnPlacer.Spot s) => TileOf(s.Position).ToString()).Distinct().ToArray()));
				});
			}
			finally
			{
				if (on)
				{
					SetLettersInside(value: false);
				}
			}
		}
	}

	private static (int x, int z) TileOf(Vector3 v)
	{
		return PlacementPlanner.Key(v.x, v.z);
	}

	private static HashSet<(int x, int z)> FrontRowSet(SpawnPlacer placer)
	{
		Bounds b = placer.LotBounds;
		Vector3 outside = placer.FrontDoor - new Vector3(0f, 0f, 1f);
		return new HashSet<(int x, int z)>(PlacementPlanner.FrontRows(b.min.x, b.max.x, TileOf(outside), null));
	}

	private IEnumerator StackChecksCore(SpawnPlacer placer, PickerEntry hob)
	{
		World world = World.DefaultGameObjectInjectionWorld;
		InRestaurant(out var em);
		TileManager tm = placer.GameTiles;
		Vector3 door = placer.FrontDoor;
		Vector3 outsideDoor = door - new Vector3(0f, 0f, 1f);
		(int x, int z) entrance = TileOf(door);
		(int x, int z) outsideKey = TileOf(outsideDoor);
		HashSet<(int x, int z)> rows = FrontRowSet(placer);
		HashSet<(int x, int z)> before = placer.OccupiedTiles();
		HashSet<Entity> portableBefore = new HashSet<Entity>(PortableItems(em).Select((((int x, int z) tile, Entity e) p) => p.e));
		HashSet<(int x, int z)> reachBefore = GameReachable(tm, entrance);
		int freeDoor = placer.FreeDoorTiles();
		// Dry run: how many fit without stacking (door area + inside), and the stack tiles.
		List<SpawnPlacer.Spot> dry = placer.Plan(1000, PlayerUpdatePatch.LocalPlayerPosition);
		int capacity = dry.Count((SpawnPlacer.Spot s) => s.Kind != Placement.Stacked);
		int stackTiles = placer.CurrentStackTiles().Count;
		int total = Math.Max(60, capacity + 2 * Math.Max(rows.Count, 1) + 5);
		Info("stack: door " + door + ", " + freeDoor + " free door tiles, " + capacity + " items fit without stacking, " + rows.Count + " post-row tiles (" + stackTiles + " stackable now), requesting " + total);
		Check("stack: dry run of 1000 hands out 1000 (none lost)", dry.Count == 1000 && dry.Skip(capacity).All((SpawnPlacer.Spot s) => s.Kind == Placement.Stacked), dry.Count.ToString());
		Check("stack: dry run: no 'outside' step between inside and stacking (stack tiles exist)", stackTiles == 0 || dry.All((SpawnPlacer.Spot s) => s.Kind != Placement.Outside), string.Join(", ", PlacementPlanner.Summarise(dry.Select((SpawnPlacer.Spot s) => s.Kind)).Select(((Placement kind, int count) p) => p.kind + " " + p.count).ToArray()));
		// Starting loadout / night shop path: SpawnService.Place with the Booking Desk tile kept free.
		Step("stack: loadout / night shop path (SpawnService.Place)", delegate
		{
			List<SpawnPlacer.Spot> loadout = SpawnService.Place(world, total, Vector3.zero, keepBookingDeskTile: true);
			int loadoutCapacity = loadout.Count((SpawnPlacer.Spot s) => s.Kind != Placement.Stacked);
			Check("stack: loadout path plans all " + total + " (none lost), the rest stacked", loadout.Count == total && loadout.Skip(loadoutCapacity).All((SpawnPlacer.Spot s) => s.Kind == Placement.Stacked) && loadout.Any((SpawnPlacer.Spot s) => s.Kind == Placement.Stacked), loadout.Count + " planned, " + loadoutCapacity + " unstacked");
			Check("stack: loadout path keeps the Booking Desk tile (one tile fewer before stacking)", freeDoor == 0 || loadoutCapacity == capacity - 1, loadoutCapacity + " vs " + capacity);
		});
		float clearUntil = Time.unscaledTime + ToastTiming.Lifetime + 1f;
		while ((SpawnToast.Active.Count > 0 || SpawnToast.Waiting > 0) && Time.unscaledTime < clearUntil)
		{
			yield return null;
		}
		int historyBefore = SpawnToast.History.Count;
		List<SpawnPlacer.Spot> spots = new List<SpawnPlacer.Spot>();
		List<Entity> created = new List<Entity>();
		List<(int x, int z)> playerTiles = PlayerTiles(em);
		Step("stack: spawn", delegate
		{
			// Picker sidebar path, batches of at most 100 (the request limit) in one frame.
			int left = total;
			while (left > 0)
			{
				int n = Math.Min(100, left);
				Check("stack: spawn batch ×" + n, SpawnService.Spawn(hob, originalPrice: false, n, out var error) == SpawnService.Outcome.Spawned, error);
				spots.AddRange(SpawnService.LastSpots);
				created.AddRange(SpawnService.LastEntities);
				left -= n;
			}
		});
		List<(int x, int z)> keys = spots.Select((SpawnPlacer.Spot s) => TileOf(s.Position)).ToList();
		Info("stack: placed " + string.Join(", ", PlacementPlanner.Summarise(spots.Select((SpawnPlacer.Spot s) => s.Kind)).Select(((Placement kind, int count) p) => p.kind + " " + p.count).ToArray()));
		Check("stack: " + total + " requested, " + total + " placed (none lost)", spots.Count == total && created.Count == total && created.All(em.Exists), spots.Count + " spots, " + created.Count + " entities");
		Func<Placement, int> stage = (Placement k) => k switch
		{
			Placement.Door => 0,
			Placement.Indoors => 0,
			Placement.Inside => 1,
			Placement.Stacked => 3,
			_ => 9
		};
		List<int> stages = spots.Select((SpawnPlacer.Spot s) => stage(s.Kind)).ToList();
		bool ordered = stages.Zip(stages.Skip(1), (int a, int b) => a <= b).All((bool ok) => ok);
		int doorCount = spots.Count((SpawnPlacer.Spot s) => s.Kind == Placement.Door);
		int insideCount = spots.Count((SpawnPlacer.Spot s) => s.Kind == Placement.Inside);
		List<SpawnPlacer.Spot> stacked = spots.Where((SpawnPlacer.Spot s) => s.Kind == Placement.Stacked).ToList();
		Check("stack: order door -> inside -> stacked (nothing scattered outside)", ordered && (freeDoor == 0 || doorCount > 0) && insideCount > 0 && stacked.Count > 0, "door " + doorCount + ", inside " + insideCount + ", stacked " + stacked.Count);
		List<(int x, int z)> single = spots.Where((SpawnPlacer.Spot s) => s.Kind != Placement.Stacked).Select((SpawnPlacer.Spot s) => TileOf(s.Position)).ToList();
		Check("stack: before stacking one item per tile, never on a tile that had something", single.Distinct().Count() == single.Count && !single.Any(before.Contains), single.Count + " tiles");
		List<(int x, int z)> stackKeys = stacked.Select((SpawnPlacer.Spot s) => TileOf(s.Position)).Distinct().ToList();
		List<(int x, int z)> offRows = stackKeys.Where(((int x, int z) k) => !rows.Contains(k) || PlacementPlanner.InDoorLane(k, entrance) || placer.IsInsideTile(new Vector3(k.x, 0f, k.z)) || tm.GetTile(new Vector3(k.x, 0f, k.z)).HasFeature).ToList();
		Check("stack: only on the post rows in front of the door (no door lane, no wall, never inside)", stackKeys.Count > 0 && offRows.Count == 0, stackKeys.Count + " stack tiles; wrong: " + string.Join(" ", offRows.Select(((int x, int z) k) => k.ToString()).ToArray()));
		List<(int x, int z)> withFurniture = stackKeys.Where(((int x, int z) k) => AllItemsOn(em, k).Any((Entity e) => !SpawnPlacer.IsStackable(em, e))).ToList();
		Check("stack: never on furniture / parcels / markers (only blueprint letters, blueprints, decor rolls on a stack)", withFurniture.Count == 0, string.Join(" ", withFurniture.Select(((int x, int z) k) => k + ": " + string.Join("+", AllItemsOn(em, k).Select((Entity e) => OccupantName(em, e)).ToArray())).ToArray()));
		Check("stack: no item (stacked or not) on a tile a player stands on", !keys.Any(playerTiles.Contains), "players at " + string.Join(" ", playerTiles.Select(((int x, int z) k) => k.ToString()).ToArray()));
		// Heights over every stack tile (existing items included): even.
		Dictionary<(int x, int z), int> heights = new Dictionary<(int x, int z), int>();
		foreach (((int x, int z) tile, Entity e) item in PortableItems(em))
		{
			if (rows.Contains(item.tile))
			{
				heights.TryGetValue(item.tile, out int n);
				heights[item.tile] = n + 1;
			}
		}
		List<int> stackHeights = placer.CurrentStackTiles().Select((((int x, int z) tile, int height) t) => t.height).ToList();
		Info("stack: heights " + string.Join(" ", stackKeys.OrderBy(((int x, int z) k) => k.x).ThenBy(((int x, int z) k) => k.z).Select(((int x, int z) k) => k.x + "," + k.z + "=" + (heights.TryGetValue(k, out int h) ? h : 0)).ToArray()));
		Check("stack: heights even over the stack tiles (max - min <= 1)", stackHeights.Count > 0 && stackHeights.Max() - stackHeights.Min() <= 1, (stackHeights.Count > 0) ? (stackHeights.Min() + ".." + stackHeights.Max() + " over " + stackHeights.Count) : "none");
		// Walking up to every stack (letters / blueprints on the way may be carried off, furniture not).
		HashSet<(int x, int z)> outdoor = OutdoorWalkable(em, tm, outsideKey, placer.LotBounds);
		List<(int x, int z)> unreachable = stackKeys.Where(((int x, int z) k) => !Neighbours(k).Any(((int x, int z) n) => outdoor.Contains(n) && tm.CanReach(new Vector3(n.x, 0f, n.z), new Vector3(k.x, 0f, k.z)))).ToList();
		Check("stack: every stack can be walked up to from the front door", unreachable.Count == 0, outdoor.Count + " outdoor tiles walkable; not: " + string.Join(" ", unreachable.Select(((int x, int z) k) => k.ToString()).ToArray()));
		string name = ApplianceRegistry.GetDisplayName(hob);
		List<string> newToasts = SpawnToast.History.Skip(historyBefore).ToList();
		Check("stack: toast names the stacking", newToasts.Any((string t) => Enumerable.Range(1, 100).Any((int n) => t == SpawnToast.Compose(name, isDecor: false, n, Placement.Stacked))), string.Join(" | ", newToasts.Where((string t) => t.Contains(L10n.T("(stacked at the door, no free tile left)"))).Take(2).ToArray()));
		Check("stack: stacked toast text in the game's language", L10n.T("(stacked at the door, no free tile left)").Length > 0 && SpawnToast.Compose(name, isDecor: false, 3, Placement.Stacked) != SpawnToast.Compose(name, isDecor: false, 3, Placement.Outside));
		yield return CaptureWorld("stack_world");
		for (int f = 0; f < 30; f++)
		{
			yield return null;
		}
		if (!InRestaurant(out em))
		{
			Skip("stack: items after creation", "left the restaurant");
			yield break;
		}
		// Every item exists on its tile (a letter, or its blueprint once AutoOpenEnvelopes opened it).
		Dictionary<(int x, int z), int> expected = keys.GroupBy(((int x, int z) k) => k).ToDictionary((IGrouping<(int x, int z), (int x, int z)> g) => g.Key, (IGrouping<(int x, int z), (int x, int z)> g) => g.Count());
		Dictionary<(int x, int z), List<Entity>> found = NewItemsByTile(em, portableBefore);
		List<string> missing = expected.Where((KeyValuePair<(int x, int z), int> p) => !found.TryGetValue(p.Key, out var l) || l.Count != p.Value).Select((KeyValuePair<(int x, int z), int> p) => p.Key + " " + (found.TryGetValue(p.Key, out var l) ? l.Count : 0) + "/" + p.Value).ToList();
		int foundTotal = found.Where((KeyValuePair<(int x, int z), List<Entity>> p) => expected.ContainsKey(p.Key)).Sum((KeyValuePair<(int x, int z), List<Entity>> p) => p.Value.Count);
		Check("stack: all " + total + " letters / blueprints exist on their tiles after creation", missing.Count == 0 && foundTotal == total, foundTotal + " found; wrong: " + string.Join(" ", missing.Take(12).ToArray()));
		List<(int x, int z)> unregistered = expected.Keys.Where(((int x, int z) k) => tm.GetOccupant(new Vector3(k.x, 0f, k.z)) == default(Entity)).ToList();
		Check("stack: the game's TileManager sees every used tile as taken", unregistered.Count == 0, string.Join(" ", unregistered.Select(((int x, int z) k) => k.ToString()).ToArray()));
		// Walking by the game's own rules now that the TileManager has registered the new items.
		HashSet<(int x, int z)> reachAfter = GameReachable(tm, entrance);
		List<(int x, int z)> cutOff = reachBefore.Where(((int x, int z) t) => !keys.Contains(t) && !reachAfter.Contains(t)).ToList();
		Check("stack: no floor inside cut off (" + reachBefore.Count + " -> " + reachAfter.Count + " walkable)", cutOff.Count == 0, string.Join(" ", cutOff.Select(((int x, int z) k) => k.ToString()).ToArray()));
		HashSet<(int x, int z)> outdoorAfter = OutdoorWalkable(em, tm, outsideKey, placer.LotBounds);
		List<(int x, int z)> unreachableAfter = stackKeys.Where(((int x, int z) k) => !Neighbours(k).Any(((int x, int z) n) => outdoorAfter.Contains(n) && tm.CanReach(new Vector3(n.x, 0f, n.z), new Vector3(k.x, 0f, k.z)))).ToList();
		Check("stack: every stack can still be walked up to (TileManager after creation)", unreachableAfter.Count == 0, string.Join(" ", unreachableAfter.Select(((int x, int z) k) => k.ToString()).ToArray()));
		List<(int x, int z)> trapped = PlayerTiles(em).Where(((int x, int z) p) => !reachAfter.Contains(p) && !Neighbours(p).Any(reachAfter.Contains) && !outdoorAfter.Contains(p) && !Neighbours(p).Any(outdoorAfter.Contains)).ToList();
		Check("stack: every player can still walk to the door", trapped.Count == 0, playerTiles.Count + " players; trapped: " + string.Join(" ", trapped.Select(((int x, int z) k) => k.ToString()).ToArray()));
		Vector3 home = PlayerUpdatePatch.LocalPlayerPosition;
		yield return PickUpFromStack(em, tm, placer, stackKeys, portableBefore);
		Component chef = LocalPlayerView();
		if (chef != null)
		{
			yield return Teleport(chef, TileOf(home), Vector3.forward);
		}
		// Clean up: every new letter / blueprint (also the ones put down by the pick-up test).
		if (InRestaurant(out em))
		{
			int removed = 0;
			foreach (List<Entity> list in NewItemsByTile(em, portableBefore).Values)
			{
				foreach (Entity e in list)
				{
					if (em.Exists(e))
					{
						em.DestroyEntity(e);
						removed++;
					}
				}
			}
			foreach (Entity e in created)
			{
				if (em.Exists(e) && !em.HasComponent<CHeldBy>(e))
				{
					em.DestroyEntity(e);
					removed++;
				}
			}
			Info("stack: removed the " + removed + " test letters / blueprints");
		}
		for (int f = 0; f < 20; f++)
		{
			yield return null;
		}
		if (InRestaurant(out em))
		{
			int left = NewItemsByTile(em, portableBefore).Values.Sum((List<Entity> l) => l.Count);
			Check("stack: test items cleaned up", left == 0, left + " left");
		}
	}

	/// <summary>
	/// A player picks items off a stack with the real keyboard (P = grab, W held so the chef faces the stack; the
	/// mouse pointer is moved onto the stack too, for pointer-targeting mods): each press takes exactly one item, the
	/// rest stay, and the next one becomes the tile's occupant (interactable). The item is put down on a free tile.
	/// </summary>
	private IEnumerator PickUpFromStack(EntityManager em, TileManager tm, SpawnPlacer placer, List<(int x, int z)> stackKeys, HashSet<Entity> portableBefore)
	{
		Vector3 outside = placer.FrontDoor - new Vector3(0f, 0f, 1f);
		int frontZ = Mathf.RoundToInt(outside.z) - 1;
		Dictionary<(int x, int z), List<Entity>> items = NewItemsByTile(em, portableBefore);
		(int x, int z)? target = null;
		(int x, int z) stand = default((int x, int z));
		(int x, int z) drop = default((int x, int z));
		foreach ((int x, int z) k in stackKeys.Where(((int x, int z) k) => k.z == frontZ).OrderBy(((int x, int z) k) => Mathf.Abs(k.x - outside.x)))
		{
			(int x, int z) s = (k.x, k.z - 1);
			if (!items.TryGetValue(k, out var l) || l.Count < 3 || !FreeOutdoor(em, tm, s))
			{
				continue;
			}
			(int x, int z)[] drops = new (int x, int z)[3]
			{
				(s.x, s.z - 1),
				(s.x - 1, s.z),
				(s.x + 1, s.z)
			};
			(int x, int z)? d = drops.Where(((int x, int z) t) => FreeOutdoor(em, tm, t)).Select(((int x, int z) t) => ((int x, int z)?)t).FirstOrDefault();
			if (d.HasValue)
			{
				target = k;
				stand = s;
				drop = d.Value;
				break;
			}
		}
		if (!target.HasValue)
		{
			Check("stack: a stack of 3+ with a free tile in front for the chef", ok: false, stackKeys.Count + " stack tiles");
			yield break;
		}
		Entity player = LocalPlayerEntity(em);
		Component view = LocalPlayerView();
		if (player == Entity.Null || view == null)
		{
			Check("stack: local player found for the pick-up", ok: false, "entity " + player + ", view " + (view != null));
			yield break;
		}
		(int x, int z) t0 = target.Value;
		Info("stack: pick-up test at " + t0 + " (" + items[t0].Count + " items), chef on " + stand + ", put-down on " + drop + ", app focused " + Application.isFocused);
		List<Entity> taken = new List<Entity>();
		int opens = 0;
		for (int round = 1; round <= 2; round++)
		{
			List<Entity> on = ItemsOn(em, t0, portableBefore);
			Entity held = Entity.Null;
			// Vanilla: grabbing a blueprint LETTER opens it in place (OpenLetter: the letter becomes its blueprint on
			// the same tile, nothing is held); grabbing an opened blueprint picks it up. Each press must change exactly
			// one item. AutoOpenEnvelopes (test environment) usually has opened them already.
			for (int press = 1; press <= 4 && held == Entity.Null; press++)
			{
				List<Entity> was = ItemsOn(em, t0, portableBefore);
				int lettersWere = was.Count((Entity e) => em.HasComponent<CLetterBlueprint>(e));
				yield return Teleport(view, stand, Vector3.forward);
				yield return PressKeys(new string[2] { "P", "W" }, new Vector3(t0.x, 0f, t0.z));
				held = Held(em, player);
				List<Entity> now = ItemsOn(em, t0, portableBefore);
				int lettersNow = now.Count((Entity e) => em.HasComponent<CLetterBlueprint>(e));
				if (held != Entity.Null)
				{
					on = was;
					break;
				}
				bool openedOne = now.Count == was.Count && lettersNow == lettersWere - 1;
				Check("stack: pick-up " + round + ", press " + press + ": grab on a stacked letter opens exactly one (it stays on the stack as a blueprint)", openedOne, was.Count + " -> " + now.Count + " items, letters " + lettersWere + " -> " + lettersNow);
				if (!openedOne)
				{
					yield break;
				}
				opens++;
			}
			List<Entity> after = ItemsOn(em, t0, portableBefore);
			Entity occupant = tm.GetOccupant(new Vector3(t0.x, 0f, t0.z));
			Check("stack: pick-up " + round + " takes exactly one item off the stack", held != Entity.Null && on.Contains(held) && after.Count == on.Count - 1 && !after.Contains(held) && after.All(on.Contains), "held " + held + " (from the stack " + on.Contains(held) + "), " + on.Count + " -> " + after.Count + " on the tile");
			Check("stack: pick-up " + round + ": the held item is an opened blueprint (individually purchasable / placeable)", held != Entity.Null && em.HasComponent<CApplianceBlueprint>(held), (held == Entity.Null) ? "nothing held" : OccupantName(em, held));
			Check("stack: pick-up " + round + ": the next item is the tile's occupant (can be picked up next)", after.Count == 0 || after.Contains(occupant), "occupant " + occupant);
			if (held == Entity.Null)
			{
				yield break;
			}
			taken.Add(held);
			// Put it down on a free tile next to the chef.
			Vector3 dir = new Vector3(drop.x - stand.x, 0f, drop.z - stand.z);
			string key = (dir.z < 0f) ? "S" : ((dir.x < 0f) ? "A" : "D");
			yield return Teleport(view, stand, dir);
			yield return PressKeys(new string[2] { "P", key }, new Vector3(drop.x, 0f, drop.z));
			Entity still = Held(em, player);
			bool down = still == Entity.Null && em.Exists(held) && !em.HasComponent<CHeldBy>(held);
			Check("stack: pick-up " + round + ": put down again", down, "still holding " + still + ", item at " + (em.Exists(held) ? em.GetComponentData<CPosition>(held).Position.ToString() : "gone"));
			if (!down)
			{
				yield break;
			}
			(int x, int z)? next = new (int x, int z)[3]
			{
				(stand.x, stand.z - 1),
				(stand.x - 1, stand.z),
				(stand.x + 1, stand.z)
			}.Where(((int x, int z) t) => FreeOutdoor(em, tm, t)).Select(((int x, int z) t) => ((int x, int z)?)t).FirstOrDefault();
			if (!next.HasValue)
			{
				break;
			}
			drop = next.Value;
		}
		Check("stack: two pick-ups took two different items", taken.Count == 2 && taken[0] != taken[1], string.Join(" ", taken.Select((Entity e) => e.ToString()).ToArray()) + ", " + opens + " letter(s) opened by a grab first");
		yield return BuyFromStack(em, tm, player, view, t0, stand, portableBefore);
	}

	/// <summary>
	/// Buys one blueprint off the stack by holding the act key (O; the spawns are free): vanilla PurchaseAfterDuration
	/// turns exactly that blueprint into the appliance in the chef's hands, the rest of the stack stays (a rebuyable
	/// copy may appear in its place). The bought appliance is put down and removed again.
	/// </summary>
	private IEnumerator BuyFromStack(EntityManager em, TileManager tm, Entity player, Component view, (int x, int z) t0, (int x, int z) stand, HashSet<Entity> portableBefore)
	{
		List<Entity> was = ItemsOn(em, t0, portableBefore);
		(int x, int z)? free = new (int x, int z)[3]
		{
			(stand.x, stand.z - 1),
			(stand.x - 1, stand.z),
			(stand.x + 1, stand.z)
		}.Where(((int x, int z) t) => FreeOutdoor(em, tm, t)).Select(((int x, int z) t) => ((int x, int z)?)t).FirstOrDefault();
		if (Held(em, player) != Entity.Null || !free.HasValue || !was.Any((Entity e) => em.HasComponent<CApplianceBlueprint>(e)))
		{
			Check("stack: buy one blueprint off the stack (empty hands, a free tile to put it down, an opened blueprint on the stack)", ok: false, "held " + Held(em, player) + ", free tile " + free.HasValue + ", " + was.Count + " items");
			yield break;
		}
		(int x, int z) drop = free.Value;
		yield return Teleport(view, stand, Vector3.forward);
		QueueMouse(new Vector3(t0.x, 0f, t0.z));
		yield return null;
		QueueKeys(new string[2] { "O", "W" });
		for (int i = 0; i < 4; i++)
		{
			yield return null;
		}
		QueueKeys(new string[1] { "O" });
		Entity bought = Entity.Null;
		float until = Time.realtimeSinceStartup + 6f;
		while (Time.realtimeSinceStartup < until && (bought = Held(em, player)) == Entity.Null)
		{
			yield return null;
		}
		QueueKeys(new string[0]);
		yield return new WaitForSecondsRealtime(0.8f);
		bought = Held(em, player);
		List<Entity> now = ItemsOn(em, t0, portableBefore);
		List<Entity> copies = now.Where((Entity e) => !was.Contains(e) && em.HasComponent<CApplianceBlueprint>(e) && em.GetComponentData<CApplianceBlueprint>(e).IsCopy).ToList();
		bool one = bought != Entity.Null && was.Contains(bought) && !now.Contains(bought) && now.Count == was.Count - 1 + copies.Count && now.All((Entity e) => was.Contains(e) || copies.Contains(e));
		Check("stack: holding act on a stack buys exactly one blueprint (the appliance goes into the chef's hands)", one && !em.HasComponent<CApplianceBlueprint>(bought), "held " + bought + ", " + was.Count + " -> " + now.Count + " on the tile, " + copies.Count + " rebuyable copy");
		if (bought == Entity.Null)
		{
			yield break;
		}
		Vector3 dir = new Vector3(drop.x - stand.x, 0f, drop.z - stand.z);
		string key = (dir.z < 0f) ? "S" : ((dir.x < 0f) ? "A" : "D");
		yield return Teleport(view, stand, dir);
		yield return PressKeys(new string[2] { "P", key }, new Vector3(drop.x, 0f, drop.z));
		InRestaurant(out em);
		if (Held(em, player) == Entity.Null && em.Exists(bought))
		{
			Vector3 at = em.GetComponentData<CPosition>(bought).Position;
			Check("stack: the bought appliance can be put down next to the stack (not on it)", TileOf(at) != t0, "at " + at);
			em.DestroyEntity(bought);
		}
		else
		{
			Check("stack: the bought appliance can be put down next to the stack (not on it)", ok: false, "still holding " + Held(em, player));
		}
		foreach (Entity copy in copies)
		{
			if (em.Exists(copy))
			{
				em.DestroyEntity(copy);
			}
		}
	}

	private static bool FreeOutdoor(EntityManager em, TileManager tm, (int x, int z) t)
	{
		Vector3 p = new Vector3(t.x, 0f, t.z);
		CLayoutRoomTile tile = tm.GetTile(p);
		return !Kitchen.Layouts.LayoutHelpers.IsInside(tile.Type) && !tile.HasFeature && tm.GetOccupant(p) == default(Entity) && AllItemsOn(em, t).Count == 0;
	}

	/// <summary>Outdoor tiles walkable from the outside door tile by the game's rules (letters / blueprints count as movable).</summary>
	private static HashSet<(int x, int z)> OutdoorWalkable(EntityManager em, TileManager tm, (int x, int z) start, Bounds b)
	{
		HashSet<(int x, int z)> seen = new HashSet<(int x, int z)> { start };
		Queue<(int x, int z)> queue = new Queue<(int x, int z)>();
		queue.Enqueue(start);
		while (queue.Count > 0 && seen.Count < 5000)
		{
			(int x, int z) tile = queue.Dequeue();
			foreach ((int x, int z) next in Neighbours(tile))
			{
				Vector3 p = new Vector3(next.x, 0f, next.z);
				if (seen.Contains(next) || next.x < b.min.x - 3f || next.x > b.max.x + 3f || next.z < start.z - 4 || next.z > start.z)
				{
					continue;
				}
				CLayoutRoomTile room = tm.GetTile(p);
				if (Kitchen.Layouts.LayoutHelpers.IsInside(room.Type) || room.HasFeature || !tm.CanReach(new Vector3(tile.x, 0f, tile.z), p))
				{
					continue;
				}
				Entity occupant = tm.GetOccupant(p);
				if (occupant != default(Entity) && !em.HasComponent<CAllowPlacingOver>(occupant) && !SpawnPlacer.IsStackable(em, occupant))
				{
					continue;
				}
				seen.Add(next);
				queue.Enqueue(next);
			}
		}
		return seen;
	}

	/// <summary>Every blueprint letter / blueprint / decor roll lying on a tile (not carried).</summary>
	private static List<((int x, int z) tile, Entity e)> PortableItems(EntityManager em)
	{
		List<((int x, int z) tile, Entity e)> list = new List<((int x, int z) tile, Entity e)>();
		using EntityQuery query = em.CreateEntityQuery(new EntityQueryDesc
		{
			All = new ComponentType[1] { ComponentType.ReadOnly<CPosition>() },
			Any = new ComponentType[3]
			{
				ComponentType.ReadOnly<CLetterBlueprint>(),
				ComponentType.ReadOnly<CApplianceBlueprint>(),
				ComponentType.ReadOnly<CApplyDecor>()
			},
			None = new ComponentType[1] { ComponentType.ReadOnly<CHeldBy>() }
		});
		using NativeArray<Entity> entities = query.ToEntityArray(Allocator.Temp);
		foreach (Entity e in entities)
		{
			list.Add((TileOf(em.GetComponentData<CPosition>(e).Position), e));
		}
		return list;
	}

	private static Dictionary<(int x, int z), List<Entity>> NewItemsByTile(EntityManager em, HashSet<Entity> before)
	{
		Dictionary<(int x, int z), List<Entity>> map = new Dictionary<(int x, int z), List<Entity>>();
		foreach (((int x, int z) tile, Entity e) in PortableItems(em))
		{
			if (before.Contains(e))
			{
				continue;
			}
			if (!map.TryGetValue(tile, out var list))
			{
				list = (map[tile] = new List<Entity>());
			}
			list.Add(e);
		}
		return map;
	}

	private static List<Entity> ItemsOn(EntityManager em, (int x, int z) tile, HashSet<Entity> before)
	{
		return NewItemsByTile(em, before).TryGetValue(tile, out var list) ? list : new List<Entity>();
	}

	/// <summary>Everything lying on the tile (appliances and ones still being created), carried items excluded.</summary>
	private static List<Entity> AllItemsOn(EntityManager em, (int x, int z) tile)
	{
		List<Entity> list = new List<Entity>();
		using EntityQuery query = em.CreateEntityQuery(new EntityQueryDesc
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
		using NativeArray<Entity> entities = query.ToEntityArray(Allocator.Temp);
		foreach (Entity e in entities)
		{
			if (TileOf(em.GetComponentData<CPosition>(e).Position) == tile)
			{
				list.Add(e);
			}
		}
		return list;
	}

	private static List<(int x, int z)> PlayerTiles(EntityManager em)
	{
		List<(int x, int z)> list = new List<(int x, int z)>();
		using EntityQuery query = em.CreateEntityQuery(typeof(CPlayer), typeof(CPosition));
		using NativeArray<CPosition> positions = query.ToComponentDataArray<CPosition>(Allocator.Temp);
		foreach (CPosition p in positions)
		{
			list.Add(TileOf(p.Position));
		}
		return list;
	}

	private static Entity LocalPlayerEntity(EntityManager em)
	{
		using EntityQuery query = em.CreateEntityQuery(typeof(CPlayer));
		using NativeArray<Entity> entities = query.ToEntityArray(Allocator.Temp);
		foreach (Entity e in entities)
		{
			if (em.GetComponentData<CPlayer>(e).ID == PlayerUpdatePatch.LocalPlayerId)
			{
				return e;
			}
		}
		return Entity.Null;
	}

	private static Entity Held(EntityManager em, Entity holder)
	{
		return (holder != Entity.Null && em.Exists(holder) && em.HasComponent<CItemHolder>(holder)) ? em.GetComponentData<CItemHolder>(holder).HeldItem : Entity.Null;
	}

	private static Component LocalPlayerView()
	{
		FieldInfo mine = AccessTools.Field(typeof(PlayerView), "IsMyPlayer");
		foreach (PlayerView view in UnityEngine.Object.FindObjectsOfType<PlayerView>())
		{
			if (mine != null && mine.GetValue(view) is bool b && b)
			{
				return view;
			}
		}
		return null;
	}

	/// <summary>Moves the local chef onto the tile, facing <paramref name="facing" />, and waits until the host sees it there.</summary>
	private static IEnumerator Teleport(Component view, (int x, int z) tile, Vector3 facing)
	{
		Vector3 p = new Vector3(tile.x, 0f, tile.z);
		object movement = AccessTools.Field(typeof(PlayerView), "PlayerMovementComp")?.GetValue(view);
		Transform root = (movement != null) ? (AccessTools.Field(movement.GetType(), "RootTransform")?.GetValue(movement) as Transform) : null;
		object body = (movement != null) ? AccessTools.Field(movement.GetType(), "Rigidbody")?.GetValue(movement) : null;
		Quaternion rotation = Quaternion.LookRotation(facing.normalized, Vector3.up);
		if (body != null)
		{
			body.GetType().GetProperty("velocity")?.SetValue(body, Vector3.zero);
			body.GetType().GetProperty("position")?.SetValue(body, p);
			body.GetType().GetProperty("rotation")?.SetValue(body, rotation);
		}
		if (root != null)
		{
			root.position = p;
			root.rotation = rotation;
		}
		yield return new WaitForSecondsRealtime(0.6f);
	}

	/// <summary>Real Input System key presses (reflection): the keys down for 4 frames, then up. Moves the mouse onto <paramref name="pointAt" /> first.</summary>
	private static IEnumerator PressKeys(string[] keyNames, Vector3 pointAt)
	{
		QueueMouse(pointAt);
		yield return null;
		QueueKeys(keyNames);
		for (int i = 0; i < 4; i++)
		{
			yield return null;
		}
		QueueKeys(new string[0]);
		yield return new WaitForSecondsRealtime(0.8f);
	}

	private static bool QueueKeys(string[] keyNames)
	{
		try
		{
			Type inputSystem = Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem");
			Type keyType = Type.GetType("UnityEngine.InputSystem.Key, Unity.InputSystem");
			Type stateType = Type.GetType("UnityEngine.InputSystem.LowLevel.KeyboardState, Unity.InputSystem");
			IEnumerable devices = inputSystem?.GetProperty("devices")?.GetValue(null) as IEnumerable;
			object keyboard = devices?.Cast<object>().FirstOrDefault((object d) => (d.GetType().GetProperty("path")?.GetValue(d) as string) == "/Keyboard");
			if (keyboard == null || keyType == null || stateType == null)
			{
				return false;
			}
			Array keys = Array.CreateInstance(keyType, keyNames.Length);
			for (int i = 0; i < keyNames.Length; i++)
			{
				keys.SetValue(Enum.Parse(keyType, keyNames[i]), i);
			}
			object state = Activator.CreateInstance(stateType, keys);
			MethodInfo queue = inputSystem.GetMethods().First((MethodInfo m) => m.Name == "QueueStateEvent" && m.IsGenericMethodDefinition && m.GetParameters().Length == 3).MakeGenericMethod(stateType);
			queue.Invoke(null, new object[3] { keyboard, state, -1.0 });
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[Dory's Appliance Picker] self-test: queue keys failed: " + ex.Message);
			return false;
		}
	}

	/// <summary>Puts the (virtual) mouse pointer over a world position (only inside the game; the OS cursor stays).</summary>
	private static void QueueMouse(Vector3 world)
	{
		try
		{
			Camera camera = Camera.main;
			if (camera == null)
			{
				return;
			}
			Vector3 screen = camera.WorldToScreenPoint(world);
			Type inputSystem = Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem");
			Type stateType = Type.GetType("UnityEngine.InputSystem.LowLevel.MouseState, Unity.InputSystem");
			IEnumerable devices = inputSystem?.GetProperty("devices")?.GetValue(null) as IEnumerable;
			object mouse = devices?.Cast<object>().FirstOrDefault((object d) => (d.GetType().GetProperty("path")?.GetValue(d) as string) == "/Mouse");
			if (mouse == null || stateType == null)
			{
				return;
			}
			object state = Activator.CreateInstance(stateType);
			stateType.GetField("position")?.SetValue(state, new Vector2(screen.x, screen.y));
			MethodInfo queue = inputSystem.GetMethods().First((MethodInfo m) => m.Name == "QueueStateEvent" && m.IsGenericMethodDefinition && m.GetParameters().Length == 3).MakeGenericMethod(stateType);
			queue.Invoke(null, new object[3] { mouse, state, -1.0 });
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[Dory's Appliance Picker] self-test: queue mouse failed: " + ex.Message);
		}
	}
}
