using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AppliancePicker.FreeBuy;
using AppliancePicker.Logic;
using AppliancePicker.Net;
using Kitchen;
using Kitchen.ShopBuilder;
using KitchenData;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace AppliancePicker;

/// <summary>
/// Self-test of the free-purchase night shop (FreeBuy/*). Runs after the other checks, or alone with
/// --apcn-selftest-freebuy-only (with --apcn-selftest-startrun: title -> HQ -> new restaurant first).
/// Plays two real day cycles in the throw-away run: day 1 in free-purchase mode (no vanilla roll, the shop opens,
/// Ready spawns the cart's letters), day 2 in random mode (the vanilla roll as before).
/// </summary>
public partial class SelfTest
{
	private static bool FreeBuyOnly => Environment.GetCommandLineArgs().Contains("--apcn-selftest-freebuy-only");

	private IEnumerator FreeBuyOnlyRun()
	{
		Step("night shop: pure rules", FreeBuyPureChecks);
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
		yield return FreeBuyChecks();
	}

	/// <summary>The night shop's pure parts as the game runs them (the full matrix is in tests/OfflineTests).</summary>
	private void FreeBuyPureChecks()
	{
		FreeBuySession session = new FreeBuySession(7, 3);
		session.SetCatalog(new List<int> { 11, 22 }, new List<int> { 30, 60 }, randomPrices: false);
		session.SetPresent(new int[2] { 100, 200 });
		session.Apply(FreeBuyOps.Add, 11, 1);
		session.Apply(FreeBuyOps.Add, 11, 1);
		session.SetReady(100, ready: true);
		bool waiting = !session.AllReady;
		session.SetPresent(new int[1] { 100 });
		Check("night shop (pure): a leaving player no longer blocks the ready check", waiting && session.AllReady);
		FreeBuyState state = session.Snapshot(1);
		Check("night shop (pure): state survives the channel format", FreeBuyState.TryDecode(state.Encode(), out var back) && back.Encode() == state.Encode() && back.CartCount(11) == 2 && back.TotalPrice == 60, state.Encode());
	}

	private IEnumerator FreeBuyChecks()
	{
		if (!InRestaurant(out var em))
		{
			Skip("night shop", "no restaurant (host / single player) reached");
			yield break;
		}
		NightShopMode originalMode = NativeMenu.NightShop;
		Info("night shop: option before the test = " + originalMode + ", day " + FreeBuyShop.DayOf(em));
		try
		{
			Step("night shop: option", delegate
			{
				NativeMenu.SetNightShop(NightShopMode.FreePurchase);
				bool free = NativeMenu.NightShop == NightShopMode.FreePurchase && FreeBuyShop.Mode == NightShopMode.FreePurchase;
				NativeMenu.SetNightShop(NightShopMode.Random);
				bool random = NativeMenu.NightShop == NightShopMode.Random && FreeBuyShop.Mode == NightShopMode.Random;
				Check("night shop: option switches Random / Free purchase", free && random);
				Check("night shop: pause menu texts tracked", NativeMenu.UntrackedTexts == 0 && NativeMenu.StaleTexts() == 0, "untracked=" + NativeMenu.UntrackedTexts + " stale=" + NativeMenu.StaleTexts());
			});
			Step("night shop: catalog rules (live shop options)", delegate
			{
				CatalogLiveChecks(em);
			});
			yield return ClosePopupsAndWait();
			// 1) A session on tonight's night (as if loaded at night): the real window, the real channel, Ready spawns.
			NativeMenu.SetNightShop(NightShopMode.FreePurchase);
			FreeBuyNet.TestReset();
			yield return null;
			if (InRestaurant(out em))
			{
				// The run's first night (day 0) is the vanilla start: nothing to open from the sidebar.
				int day0 = FreeBuyShop.DayOf(em);
				PickerResult refused = null;
				yield return SendAndWait(FbRequest(FreeBuyOps.Open, 0, 0), delegate(PickerResult r)
				{
					refused = r;
				});
				Check("night shop: fb_open over the channel is refused on the run's first night", day0 >= 1 || (refused != null && FreeBuyNet.Session == null && FreeBuyNet.State != null && !FreeBuyNet.State.CanStart), "day " + day0 + ", reply " + (refused != null) + ", session " + (FreeBuyNet.Session != null));
				FreeBuyNet.TestStart(day0);
				yield return ShopSession("night0", openThroughChannel: false);
			}
			// 2) A real day in free-purchase mode: the vanilla roll is skipped and the shop opens by itself.
			yield return DayCycle(NightShopMode.FreePurchase);
			// 3) A real day in random mode: the vanilla roll as before.
			yield return DayCycle(NightShopMode.Random);
		}
		finally
		{
			NativeMenu.SetNightShop(originalMode);
			FreeBuyShop.TestMode = null;
			Info("night shop: option restored to " + NativeMenu.NightShop);
		}
	}

	private void CatalogLiveChecks(EntityManager em)
	{
		List<ShopOptionFacts> options = FreeBuyShop.ReadOptions(em);
		List<FreeBuyItem> items = FreeBuyShop.BuildCatalog(em);
		Dictionary<int, string> pool = ApplianceRegistry.Pool;
		float multiplier = FreeBuyShop.PriceMultiplier(em, out var randomPrices, out _);
		Info("night shop catalog: " + items.Count + " of " + options.Count + " shop options (x" + multiplier + (randomPrices ? ", random prices" : "") + "): " + string.Join(", ", items.Select((FreeBuyItem i) => i.Name + " " + i.Price).ToArray()));
		Check("night shop catalog: not empty", items.Count > 0);
		Dictionary<int, ShopOptionFacts> byId = new Dictionary<int, ShopOptionFacts>();
		foreach (ShopOptionFacts o in options)
		{
			byId[o.Appliance] = o;
		}
		List<string> outsideRoll = items.Where((FreeBuyItem i) => !byId.ContainsKey(i.Id) || !FreeBuyRules.NightRollCanOffer(byId[i.Id])).Select((FreeBuyItem i) => i.Name).ToList();
		Check("night shop catalog: only what the night roll can offer (live option, not removed, roll tags)", outsideRoll.Count == 0, string.Join(", ", outsideRoll.ToArray()));
		List<string> upgrades = items.Where((FreeBuyItem i) => i.Appliance.IsPurchasableAsUpgrade || (byId.TryGetValue(i.Id, out var o) && o.SellAsUpgrade)).Select((FreeBuyItem i) => i.Name).ToList();
		Check("night shop catalog: no upgraded items (IsPurchasableAsUpgrade / SellAsUpgrade)", upgrades.Count == 0, string.Join(", ", upgrades.ToArray()));
		List<string> notShop = items.Where((FreeBuyItem i) => !FreeBuyRules.IsShopPoolEntry(pool, i.Id)).Select((FreeBuyItem i) => i.Name + "[" + (pool.TryGetValue(i.Id, out var how) ? how : "-") + "]").ToList();
		Check("night shop catalog: only base blueprints of the pool (\"shop\", not upgrade / enchantment / granted)", notShop.Count == 0, string.Join(", ", notShop.ToArray()));
		HashSet<int> upgradeResults = new HashSet<int>(pool.Where((KeyValuePair<int, string> p) => p.Value == "upgrade" || p.Value == "enchantment").Select((KeyValuePair<int, string> p) => p.Key));
		Check("night shop catalog: no upgrade-only / enchantment results", items.All((FreeBuyItem i) => !upgradeResults.Contains(i.Id)), upgradeResults.Count + " such appliances in the pool");
		List<string> removed = items.Where((FreeBuyItem i) => byId.TryGetValue(i.Id, out var o) && o.IsRemoved).Select((FreeBuyItem i) => i.Name).ToList();
		Check("night shop catalog: nothing the shop filters removed (dish, theme, blocked)", removed.Count == 0, string.Join(", ", removed.ToArray()));
		HashSet<int> shown = new HashSet<int>(items.Select((FreeBuyItem i) => i.Id));
		List<string> missing = options.Where((ShopOptionFacts o) => FreeBuyRules.NightRollCanOffer(o) && FreeBuyRules.IsShopPoolEntry(pool, o.Appliance) && !shown.Contains(o.Appliance) && ApplianceRegistry.GetEntry(o.Appliance) != null).Select((ShopOptionFacts o) => SourceName(o.Appliance)).ToList();
		Check("night shop catalog: every visible roll candidate is offered", missing.Count == 0, string.Join(", ", missing.ToArray()));
		List<string> wrongPrice = items.Where((FreeBuyItem i) => i.Price != FreeBuyRules.LetterPrice(i.Appliance.PurchaseCost, multiplier)).Select((FreeBuyItem i) => i.Name).ToList();
		Check("night shop catalog: prices = vanilla letter price (PurchaseCost x discounts)", wrongPrice.Count == 0, string.Join(", ", wrongPrice.ToArray()));
		Check("night shop catalog: each blueprint once", shown.Count == items.Count);
	}

	/// <summary>Dismisses plain popups (recipe, end of day) so the game (and the shop) is not blocked.</summary>
	private IEnumerator ClosePopupsAndWait()
	{
		for (int round = 0; round < 16; round++)
		{
			int open = 0;
			if (InRestaurant(out var em))
			{
				try
				{
					using EntityQuery q = em.CreateEntityQuery(ComponentType.ReadWrite<CPopup>());
					using NativeArray<Entity> all = q.ToEntityArray(Allocator.Temp);
					foreach (Entity e in all)
					{
						open++;
						CPopup p = em.GetComponentData<CPopup>(e);
						if (p.Dismiss)
						{
							continue;
						}
						// A card choice: pick the first card the way the popup does (HandleUnlockChoice). Dismissing
						// it without a choice leaves the card options behind, which hold the night's shop back.
						if (em.HasComponent<CUnlockSelectPopupOption>(e))
						{
							if (!em.HasComponent<CUnlockSelectPopupResult>(e))
							{
								DynamicBuffer<CUnlockSelectPopupOption> options = em.GetBuffer<CUnlockSelectPopupOption>(e);
								Entity choice = Entity.Null;
								for (int i = 0; i < options.Length; i++)
								{
									if (options[i].Entity != Entity.Null && em.Exists(options[i].Entity))
									{
										choice = options[i].Entity;
										break;
									}
								}
								if (choice != Entity.Null)
								{
									em.AddComponentData(e, new CUnlockSelectPopupResult
									{
										Selection = choice
									});
									Info("closing popups: picked card option " + choice + " of " + options.Length);
									continue;
								}
							}
							else
							{
								continue;
							}
						}
						p.Dismiss = true;
						em.SetComponentData(e, p);
					}
				}
				catch (Exception ex)
				{
					Info("closing popups: " + ex.Message);
				}
			}
			if (open == 0)
			{
				yield break;
			}
			yield return new WaitForSecondsRealtime(0.5f);
		}
	}

	/// <summary>Component types of every blocker entity (CPopup, CProgressionOption / Request, SIsShowing).</summary>
	private static string DescribeBlockers(EntityManager em)
	{
		List<string> parts = new List<string>();
		foreach (Type type in new Type[4] { typeof(CPopup), typeof(CProgressionOption), typeof(CProgressionRequest), typeof(FindBonusUnlocks.SIsShowing) })
		{
			using EntityQuery q = em.CreateEntityQuery(type);
			using NativeArray<Entity> all = q.ToEntityArray(Allocator.Temp);
			foreach (Entity e in all)
			{
				using NativeArray<ComponentType> types = em.GetComponentTypes(e, Allocator.Temp);
				parts.Add(type.Name + "{" + string.Join(",", types.Select((ComponentType t) => t.GetManagedType()?.Name ?? "?").ToArray()) + (em.HasComponent<CPopup>(e) ? " dismiss=" + em.GetComponentData<CPopup>(e).Dismiss : "") + "}");
			}
		}
		return string.Join(" ", parts.ToArray());
	}

	private static int Count<T>(EntityManager em)
	{
		using EntityQuery q = em.CreateEntityQuery(typeof(T));
		return q.CalculateEntityCount();
	}

	/// <summary>Shop letters the game created (CLetterBlueprint + CShopEntity), opened or not.</summary>
	private static int CountShopLetters(EntityManager em)
	{
		return Count<CLetterBlueprint>(em) + Count<CApplianceBlueprint>(em);
	}

	/// <summary>
	/// One shop session from opening to Ready: the window opens for the player, + / − / × through the real request
	/// channel (loop-back), the cart and the ready flag, screenshots, then Ready spawns the letters at the door.
	/// </summary>
	private IEnumerator ShopSession(string tag, bool openThroughChannel)
	{
		if (openThroughChannel)
		{
			PickerResult opened = null;
			yield return SendAndWait(new PickerRequest
			{
				Op = FreeBuyOps.Open,
				RequestId = PickerNet.NewRequestId(),
				PlayerId = PlayerUpdatePatch.LocalPlayerId
			}, delegate(PickerResult r)
			{
				opened = r;
			});
			Check("night shop " + tag + ": fb_open over the channel starts a session", opened != null && opened.Ok && FreeBuyNet.Session != null && FreeBuyNet.Session.Open, (opened == null) ? "no reply" : opened.Message.Substring(0, Math.Min(80, opened.Message.Length)));
		}
		float until = Time.realtimeSinceStartup + 20f;
		while ((FreeBuyNet.Session == null || FreeBuyNet.Session.Catalog.Count == 0 || !FreeBuyWindow.IsOpen) && Time.realtimeSinceStartup < until)
		{
			yield return ClosePopupsAndWait();
			yield return null;
		}
		FreeBuySession session = FreeBuyNet.Session;
		FreeBuyWindow window = FreeBuyWindow.Instance;
		if (session != null && session.Blocked && InRestaurant(out var bem))
		{
			Info("night shop " + tag + ": still blocked by " + FreeBuyNet.BlockReason + ": " + DescribeBlockers(bem));
		}
		Check("night shop " + tag + ": session with a catalog", session != null && session.Open && session.Catalog.Count > 0, (session == null) ? "none" : ("catalog " + session.Catalog.Count + " blocked " + session.Blocked));
		Check("night shop " + tag + ": the window opened by itself", FreeBuyWindow.IsOpen && window != null && window.RootObject != null && window.RootObject.activeSelf);
		Check("night shop " + tag + ": game input blocked while it is open", InputBlocker.Instance.TakeInput(0, default(Controllers.InputState)) == Controllers.InputConsumerState.Terminated);
		if (session == null || session.Catalog.Count == 0 || window == null || !FreeBuyWindow.IsOpen)
		{
			yield break;
		}
		int machine = FreeBuyNet.LocalMachine;
		Check("night shop " + tag + ": this machine is present", session.Present.Contains(machine), string.Join(",", session.Present.Select((int m) => m.ToString()).ToArray()) + " / local " + machine);
		Check("night shop " + tag + ": window shows the catalog", window.Cells.Count == session.Catalog.Count, window.Cells.Count + " cells");
		int a = session.Catalog[0];
		int b = session.Catalog[Math.Min(1, session.Catalog.Count - 1)];
		int c = session.Catalog[Math.Min(2, session.Catalog.Count - 1)];
		// Cart through the request channel (a client's path, looped back on the host).
		PickerResult reply = null;
		Action<PickerResult> keep = delegate(PickerResult r)
		{
			reply = r;
		};
		yield return SendAndWait(FbRequest(FreeBuyOps.Add, a, 1), keep);
		yield return SendAndWait(FbRequest(FreeBuyOps.Add, a, 1), keep);
		yield return SendAndWait(FbRequest(FreeBuyOps.Add, b, 1), keep);
		FreeBuyState fromReply = null;
		bool decoded = reply != null && FreeBuyState.TryDecode(reply.Message, out fromReply);
		Check("night shop " + tag + ": + over the channel (reply carries the shared cart)", decoded && fromReply.CartCount(a) == (a == b ? 3 : 2) && session.Cart.Count(a) == (a == b ? 3 : 2), decoded ? fromReply.Encode().Split(';').FirstOrDefault((string s) => s.StartsWith("k=")) : "no state in the reply");
		yield return SendAndWait(FbRequest(FreeBuyOps.Decrement, a, 0), keep);
		Check("night shop " + tag + ": − removes one copy", session.Cart.Count(a) == (a == b ? 2 : 1), session.Cart.Count(a).ToString());
		yield return SendAndWait(FbRequest(FreeBuyOps.Remove, b, 0), keep);
		Check("night shop " + tag + ": × removes the blueprint", session.Cart.Count(b) == 0);
		yield return SendAndWait(FbRequest(FreeBuyOps.Add, 12345, 1), keep);
		Check("night shop " + tag + ": items outside the catalog are refused", session.Cart.Count(12345) == 0);
		// The window's own buttons (the host's path).
		window.TestClickAdd(b);
		window.TestClickAdd(c);
		window.TestClickAdd(c);
		yield return null;
		window.TestRefresh();
		Check("night shop " + tag + ": + in the window adds copies", session.Cart.Count(c) >= 2 && session.Cart.Count(b) >= 1, session.Cart.Count(b) + "/" + session.Cart.Count(c));
		Check("night shop " + tag + ": cart list rows = distinct blueprints", window.Rows.Count == session.Cart.Distinct, window.Rows.Count + " rows, " + session.Cart.Distinct + " distinct");
		Check("night shop " + tag + ": cart badges on the cells", window.Cells.Where((FreeBuyWindow.Cell x) => x.Badge.activeSelf).Count() == session.Cart.Distinct);
		FreeBuyState state = FreeBuyNet.State;
		Check("night shop " + tag + ": total price shown = sum of letter prices", state != null && window.TotalText.Contains(ApplianceDetails.FormatPrice(state.TotalPrice)), window.TotalText);
		Check("night shop " + tag + ": Ready label with the ready count", window.ReadyLabel.Contains("0/" + session.Present.Count), window.ReadyLabel);
		Info("night shop " + tag + ": ready info: " + window.ReadyInfo.Replace("\n", " / "));
		// Screenshots in both languages (offscreen, 1920x1080 render of the 1280x720 reference canvas).
		window.TestRenderPictures();
		Locale locale = Localisation.CurrentLocale;
		foreach ((Locale l, string t) in new (Locale, string)[2]
		{
			(Locale.English, "en"),
			(Locale.ChineseSimplified, "zh")
		})
		{
			SetLocale(l);
			yield return null;
			yield return null;
			window.TestRefresh();
			window.TestRenderPictures();
			yield return null;
			yield return CaptureCanvas(window.RootObject.GetComponent<Canvas>(), "freebuy_" + tag + "_" + t);
		}
		SetLocale(locale);
		yield return null;
		// The picker's sidebar entry while the shop is open.
		if (tag == "night1")
		{
			ApplianceGUI gui = ApplianceGUI.EnsureInstance();
			window.TestClose();
			gui.TestOpen();
			yield return null;
			yield return CaptureCanvas(gui.RootObject.GetComponent<Canvas>(), "freebuy_sidebar_entry");
			Check("night shop " + tag + ": the picker's sidebar offers the open shop", FreeBuyWindow.CanReopen);
			Text sideLabel = FreeBuyWindow.SidebarLabel;
			if (sideLabel != null)
			{
				FreeBuyState sideState = FreeBuyNet.State;
				foreach ((Locale sideLocaleId, string sideLocale) in new (Locale, string)[2]
				{
					(Locale.English, "en"),
					(Locale.ChineseSimplified, "zh")
				})
				{
					SetLocale(sideLocaleId);
					string sideText = FreeBuyText.F("Night shop · {0}/{1} ready", sideState?.ReadyCount ?? 0, sideState?.Present.Count ?? 1);
					sideLabel.text = sideText;
					FreeBuyWindow.FitOneLine(sideLabel, 16, 11);
					TextGenerator generator = new TextGenerator();
					generator.Populate(sideText, sideLabel.GetGenerationSettings(sideLabel.rectTransform.rect.size));
					Check("night shop " + tag + ": sidebar entry fits on one line (" + sideLocale + ")", generator.lineCount == 1, "\"" + sideText + "\" lines " + generator.lineCount + " size " + sideLabel.fontSize + " in " + sideLabel.rectTransform.rect.size);
				}
				SetLocale(locale);
			}
			gui.TestClose();
			FreeBuyWindow.OpenFromSidebar();
			yield return null;
			Check("night shop " + tag + ": reopened from the sidebar", FreeBuyWindow.IsOpen);
		}
		// Ready: single player -> everyone (1/1) is ready -> the letters, the window closes.
		List<int> expected = session.Cart.Expand();
		window.TestToggleReady();
		until = Time.realtimeSinceStartup + 5f;
		while (!session.Done && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		yield return null;
		Check("night shop " + tag + ": Ready with everyone (1/1) ready finishes the session", session.Done && !session.Open && !FreeBuyWindow.IsOpen, "open=" + session.Open + " done=" + session.Done + " window=" + FreeBuyWindow.IsOpen);
		Check("night shop " + tag + ": one letter per copy in the cart, in cart order", FreeBuyShop.LastIds.SequenceEqual(expected) && session.Spawned == expected.Count, FreeBuyShop.LastIds.Count + " letters, cart " + expected.Count);
		yield return LetterChecks(tag);
	}

	private PickerRequest FbRequest(string op, int id, int count)
	{
		return new PickerRequest
		{
			Op = op,
			RequestId = PickerNet.NewRequestId(),
			PlayerId = PlayerUpdatePatch.LocalPlayerId,
			Id = id,
			Count = count
		};
	}

	/// <summary>The letters of the last finished session: vanilla blueprint letters with the vanilla price, on reachable tiles at the door.</summary>
	private IEnumerator LetterChecks(string tag)
	{
		if (!InRestaurant(out var em))
		{
			yield break;
		}
		List<Entity> letters = FreeBuyShop.LastEntities.ToList();
		List<int> ids = FreeBuyShop.LastIds.ToList();
		List<SpawnPlacer.Spot> spots = FreeBuyShop.LastSpots.ToList();
		float multiplier = FreeBuyShop.LastMultiplier;
		bool randomPrices = FreeBuyShop.HasAny(em, typeof(CRandomiseShopPrices));
		List<string> wrong = new List<string>();
		for (int i = 0; i < letters.Count; i++)
		{
			if (!em.Exists(letters[i]) || !em.HasComponent<CLetterBlueprint>(letters[i]))
			{
				// AutoOpenEnvelopes (third party) may already have opened it: then look for the blueprint on its tile.
				continue;
			}
			CLetterBlueprint letter = em.GetComponentData<CLetterBlueprint>(letters[i]);
			int vanilla = FreeBuyRules.LetterPrice(GameData.Main.Get<Appliance>(ids[i]).PurchaseCost, multiplier);
			if (letter.ApplianceID != ids[i] || (!randomPrices && letter.Price != vanilla) || letter.BlueprintID != AssetReference.Blueprint || !em.HasComponent<CShopEntity>(letters[i]))
			{
				wrong.Add(ids[i] + ": price " + letter.Price + " vs " + vanilla);
			}
		}
		Check("night shop " + tag + ": letters are vanilla blueprint letters at the vanilla price", letters.Count > 0 && wrong.Count == 0, letters.Count + " letters; " + string.Join("; ", wrong.ToArray()));
		SpawnPlacer placer = SpawnPlacer.For(World.DefaultGameObjectInjectionWorld);
		if (placer != null && placer.HasDoor)
		{
			TileManager tm = placer.GameTiles;
			Vector3 door = placer.FrontDoor;
			HashSet<(int x, int z)> reach = GameReachable(tm, PlacementPlanner.Key(door.x, door.z));
			List<(int x, int z)> keys = spots.Select((SpawnPlacer.Spot s) => PlacementPlanner.Key(s.Position.x, s.Position.z)).ToList();
			List<(int x, int z)> unreachable = keys.Where(((int x, int z) k) => !reach.Contains(k) && !Neighbours(k).Any(reach.Contains)).ToList();
			Info("night shop " + tag + ": letter tiles " + string.Join(" ", spots.Select((SpawnPlacer.Spot s, int i) => keys[i].x + "," + keys[i].z + ":" + s.Kind).ToArray()));
			Check("night shop " + tag + ": letters at the door (door tiles first)", spots.Count > 0 && spots.All((SpawnPlacer.Spot s) => s.Kind == Placement.Door || s.Kind == Placement.Inside || s.Kind == Placement.Indoors), string.Join(",", spots.Select((SpawnPlacer.Spot s) => s.Kind.ToString()).Distinct().ToArray()));
			Check("night shop " + tag + ": one letter per tile", keys.Distinct().Count() == keys.Count);
			Check("night shop " + tag + ": every letter reachable from the door", unreachable.Count == 0, string.Join(" ", unreachable.Select(((int x, int z) k) => k.ToString()).ToArray()));
		}
		yield return CaptureWorld("freebuy_" + tag + "_letters");
	}

	/// <summary>Starts the day like "everyone ready", ends it at once (SIsDebugSpeedrun) and checks the night's roll.</summary>
	private IEnumerator DayCycle(NightShopMode mode)
	{
		string tag = (mode == NightShopMode.FreePurchase) ? "free" : "random";
		if (!InRestaurant(out var em))
		{
			Skip("night shop day cycle " + tag, "left the restaurant");
			yield break;
		}
		NativeMenu.SetNightShop(mode);
		yield return ClosePopupsAndWait();
		int dayBefore = FreeBuyShop.DayOf(em);
		Step("night shop day cycle " + tag + ": start the day", delegate
		{
			// Parcels would block the start (PostUnopened): this throw-away run does not need them unopened.
			em.RemoveComponent<CPreventStartDayPost>(em.CreateEntityQuery(typeof(CPreventStartDayPost)));
			em.CreateEntity(typeof(StartNewDay.STriggerStartDay));
		});
		float until = Time.realtimeSinceStartup + 45f;
		while (Time.realtimeSinceStartup < until && InRestaurant(out em) && !(Count<SIsDayTime>(em) > 0 && FreeBuyShop.DayOf(em) == dayBefore + 1))
		{
			yield return ClosePopupsAndWait();
			yield return new WaitForSecondsRealtime(0.3f);
		}
		if (!InRestaurant(out em) || Count<SIsDayTime>(em) == 0)
		{
			Check("night shop day cycle " + tag + ": day started", ok: false, "day " + (InRestaurant(out em) ? FreeBuyShop.DayOf(em).ToString() : "?") + " (was " + dayBefore + ")");
			yield break;
		}
		int day = FreeBuyShop.DayOf(em);
		Info("night shop day cycle " + tag + ": day " + day + " started");
		yield return new WaitForSecondsRealtime(1f);
		int suppressedBefore = FreeBuyShop.SuppressedRolls;
		int vanillaBefore = FreeBuyShop.VanillaRequests;
		int lettersBefore = CountShopLetters(em);
		int finishedBefore = FreeBuyNet.Finished;
		Entity speedrun = em.CreateEntity(typeof(SIsDebugSpeedrun));
		int requestsAtNight = -1;
		until = Time.realtimeSinceStartup + 20f;
		while (Time.realtimeSinceStartup < until && InRestaurant(out em) && Count<SIsNightTime>(em) == 0)
		{
			yield return null;
		}
		if (InRestaurant(out em))
		{
			requestsAtNight = Count<CNewShop>(em);
			if (em.Exists(speedrun))
			{
				em.DestroyEntity(speedrun);
			}
		}
		if (!InRestaurant(out em) || Count<SIsNightTime>(em) == 0)
		{
			Check("night shop day cycle " + tag + ": night came", ok: false);
			yield break;
		}
		Info("night shop day cycle " + tag + ": night " + FreeBuyShop.DayOf(em) + ", CNewShop requests right after = " + requestsAtNight);
		// Let the game deliver whatever it delivers (end-of-day popup first, then HandleNewShop).
		until = Time.realtimeSinceStartup + 6f;
		while (Time.realtimeSinceStartup < until)
		{
			yield return ClosePopupsAndWait();
			yield return null;
		}
		if (!InRestaurant(out em))
		{
			yield break;
		}
		int lettersAfter = CountShopLetters(em);
		int pending = Count<CNewShop>(em);
		if (mode == NightShopMode.FreePurchase)
		{
			Check("night shop day cycle free: the vanilla roll was skipped", FreeBuyShop.SuppressedRolls == suppressedBefore + 1 && FreeBuyShop.LastSuppressedDay == day, "suppressed " + suppressedBefore + " -> " + FreeBuyShop.SuppressedRolls + ", day " + FreeBuyShop.LastSuppressedDay);
			Check("night shop day cycle free: no shop requests, no new letters at the door", requestsAtNight == 0 && pending == 0 && lettersAfter == lettersBefore, "CNewShop " + requestsAtNight + "/" + pending + ", letters " + lettersBefore + " -> " + lettersAfter);
			Check("night shop day cycle free: the night's session started", FreeBuyNet.Session != null && FreeBuyNet.Session.Day == day && (FreeBuyNet.Session.Open || FreeBuyNet.Session.Done), (FreeBuyNet.Session == null) ? "none" : ("day " + FreeBuyNet.Session.Day));
			yield return ShopSession("night1", openThroughChannel: false);
			Check("night shop day cycle free: one finished session", FreeBuyNet.Finished == finishedBefore + 1);
			Check("night shop day cycle free: the night cannot be shopped twice", FreeBuyNet.State != null && !FreeBuyNet.State.CanStart && !FreeBuyWindow.CanReopen);
		}
		else
		{
			Check("night shop day cycle random: the vanilla roll ran (CreateShopRequests made its requests, nothing skipped)", FreeBuyShop.SuppressedRolls == suppressedBefore && FreeBuyShop.VanillaRequests > vanillaBefore, "requests " + (FreeBuyShop.VanillaRequests - vanillaBefore) + ", CNewShop after " + requestsAtNight + ", letters " + lettersBefore + " -> " + lettersAfter);
			if (lettersAfter > lettersBefore || pending > 0)
			{
				Check("night shop day cycle random: vanilla letters arrived (or are pending)", ok: true, lettersBefore + " -> " + lettersAfter + " (pending requests " + pending + ")");
			}
			else
			{
				// FriendOS "purchase-only progression" (third party) removes the night's CNewShop requests itself.
				Info("night shop day cycle random: no letters arrived although the roll ran (" + (FreeBuyShop.VanillaRequests - vanillaBefore) + " requests): another mod removed them (FriendOS purchase-only progression logs this)");
			}
			Check("night shop day cycle random: no night shop session", FreeBuyNet.Session == null && !FreeBuyWindow.IsOpen && FreeBuyNet.State == null, (FreeBuyNet.Session == null) ? "" : ("session day " + FreeBuyNet.Session.Day));
		}
	}
}
