using System;
using System.Collections.Generic;
using System.Linq;
using AppliancePicker.Logic;
using UnityEngine;

namespace AppliancePicker.Net;

/// <summary>
/// The starting loadout ("Add to start"): free blueprints every new run begins with.
/// The host's loadout is the one that counts. It is saved in the host's PlayerPrefs; clients see a copy that the
/// host sends with every change (see <see cref="PickerResult.HasLoadout" />) and edit it through the request
/// channel, without anyone's approval. Single player / host / main menu edit the local loadout directly.
/// </summary>
public static class StartingLoadout
{
	public enum Outcome
	{
		/// <summary>Stored (host / single player), or sent to the host (client).</summary>
		Done,
		/// <summary>Nothing changed (limit reached, or already that count).</summary>
		Unchanged,
		/// <summary>Client without a channel: the host does not run this version of the mod.</summary>
		NoChannel
	}

	private const string PrefsKey = "dory.plateup.appliancepicker.startloadout";

	/// <summary>Replies older than this no longer hold back the host's state.</summary>
	private const float OutstandingTimeout = 10f;

	private static LoadoutList _local;

	private static LoadoutList _shared = new LoadoutList();

	private static readonly Dictionary<string, float> _outstanding = new Dictionary<string, float>();

	private static bool _subscribed;

	private static bool _broadcastPending;

	/// <summary>Raised on the main thread whenever the loadout shown to this player may have changed.</summary>
	public static event Action Changed;

	/// <summary>New runs this host supplied (self-test).</summary>
	public static int ProvidedRuns { get; private set; }

	/// <summary>What the last new run received: ID -> copies actually spawned (self-test).</summary>
	public static Dictionary<int, int> LastProvided { get; private set; } = new Dictionary<int, int>();

	/// <summary>What the last new run received as ready furniture placed in the restaurant: ID and tile (self-test).</summary>
	public static List<(int id, Vector3 position)> LastPlaced { get; private set; } = new List<(int id, Vector3 position)>();

	/// <summary>The host's own (saved) loadout.</summary>
	public static LoadoutList Local
	{
		get
		{
			if (_local == null)
			{
				_local = LoadoutList.Parse(PlayerPrefs.GetString(PrefsKey, ""));
			}
			return _local;
		}
	}

	/// <summary>The loadout this player sees and edits: the host's copy when joined to someone else's game.</summary>
	public static LoadoutList Current => PickerNet.IsClient ? _shared : Local;

	public static int Count(int id)
	{
		return Current.Count(id);
	}

	public static Outcome Add(int id, int delta)
	{
		return Apply(PickerRequest.OpLoadoutAdd, id, delta);
	}

	public static Outcome Set(int id, int count)
	{
		return Apply(PickerRequest.OpLoadoutSet, id, count);
	}

	public static Outcome Remove(int id)
	{
		return Apply(PickerRequest.OpLoadoutSet, id, 0);
	}

	public static Outcome Clear()
	{
		return Apply(PickerRequest.OpLoadoutClear, 0, 0);
	}

	/// <summary>True when the entry arrives as a free blueprint letter at the door (false: placed in the restaurant).</summary>
	public static bool IsBlueprint(int id)
	{
		return Current.IsBlueprint(id);
	}

	public static Outcome SetBlueprint(int id, bool on)
	{
		return Apply(PickerRequest.OpLoadoutBlueprint, id, on ? 1 : 0);
	}

	/// <summary>The host's switch: does a new run get the game's own starting furniture (default on)?</summary>
	public static bool OriginalFurniture => Current.OriginalFurniture;

	public static Outcome SetOriginalFurniture(bool on)
	{
		return Apply(PickerRequest.OpLoadoutOriginal, 0, on ? 1 : 0);
	}

	/// <summary>Client: asks the host for its loadout (on joining and when the window opens).</summary>
	public static void RequestSync()
	{
		EnsureSubscribed();
		if (PickerNet.IsClient && PickerChannelView.IsAvailable)
		{
			Send(PickerRequest.OpLoadoutGet, 0, 0);
		}
	}

	private static Outcome Apply(string op, int id, int count)
	{
		EnsureSubscribed();
		if (PickerNet.IsClient)
		{
			if (!PickerChannelView.IsAvailable)
			{
				return Outcome.NoChannel;
			}
			// Show the change at once; the host's answer (the real state) replaces it.
			if (!ApplyTo(_shared, op, id, count))
			{
				return Outcome.Unchanged;
			}
			if (!Send(op, id, count))
			{
				return Outcome.NoChannel;
			}
			Changed?.Invoke();
			return Outcome.Done;
		}
		if (!ApplyTo(Local, op, id, count))
		{
			return Outcome.Unchanged;
		}
		Save();
		_broadcastPending = true;
		Changed?.Invoke();
		return Outcome.Done;
	}

	private static bool Send(string op, int id, int count)
	{
		PickerRequest request = new PickerRequest
		{
			Op = op,
			RequestId = PickerNet.NewRequestId(),
			PlayerId = PlayerUpdatePatch.LocalPlayerId,
			Id = id,
			Count = count
		};
		if (!PickerChannelView.Send(request))
		{
			return false;
		}
		if (op != PickerRequest.OpLoadoutGet)
		{
			_outstanding[request.RequestId] = Time.unscaledTime;
		}
		return true;
	}

	/// <summary>Applies one loadout operation; false when nothing changed.</summary>
	internal static bool ApplyTo(LoadoutList list, string op, int id, int count)
	{
		string before = list.Encode();
		switch (op)
		{
		case PickerRequest.OpLoadoutAdd:
			if (id != 0)
			{
				list.Add(id, count);
			}
			break;
		case PickerRequest.OpLoadoutSet:
			if (id != 0)
			{
				list.Set(id, count);
			}
			break;
		case PickerRequest.OpLoadoutClear:
			list.Clear();
			break;
		case PickerRequest.OpLoadoutBlueprint:
			if (id != 0)
			{
				list.SetBlueprint(id, count != 0);
			}
			break;
		case PickerRequest.OpLoadoutOriginal:
			list.OriginalFurniture = count != 0;
			break;
		}
		return list.Encode() != before;
	}

	private static void Save()
	{
		PlayerPrefs.SetString(PrefsKey, Local.Encode());
		PlayerPrefs.Save();
	}

	/// <summary>Host: a player's request. Returns the loadout after it, which the reply carries to everyone.</summary>
	internal static string HostExecute(PickerRequest request)
	{
		if (ApplyTo(Local, request.Op, request.Id, request.Count))
		{
			Save();
			Changed?.Invoke();
		}
		return Local.Encode();
	}

	/// <summary>Host: true once after a local change, so the request handler sends the new state to every player.</summary>
	internal static bool TakeBroadcast()
	{
		bool pending = _broadcastPending;
		_broadcastPending = false;
		return pending;
	}

	internal static void EnsureSubscribed()
	{
		if (!_subscribed)
		{
			_subscribed = true;
			PickerChannelView.ResultReceived += OnResult;
		}
	}

	private static void OnResult(PickerResult result)
	{
		if (!result.HasLoadout || !PickerNet.IsClient)
		{
			return;
		}
		_outstanding.Remove(result.RequestId);
		if (_outstanding.Count > 0)
		{
			List<string> stale = new List<string>();
			foreach (KeyValuePair<string, float> pair in _outstanding)
			{
				if (Time.unscaledTime - pair.Value > OutstandingTimeout)
				{
					stale.Add(pair.Key);
				}
			}
			foreach (string key in stale)
			{
				_outstanding.Remove(key);
			}
		}
		// While own changes are still on their way, an older state would undo them on screen for a moment.
		if (_outstanding.Count > 0)
		{
			return;
		}
		LoadoutList state = LoadoutList.Parse(result.Loadout);
		if (!state.SameAs(_shared))
		{
			_shared = state;
			Changed?.Invoke();
		}
	}

	/// <summary>Host: records what a new run received (self-test and log).</summary>
	internal static void NoteProvided(Dictionary<int, int> provided, List<(int id, Vector3 position)> placed)
	{
		ProvidedRuns++;
		LastProvided = provided;
		LastPlaced = placed;
	}

	/// <summary>
	/// True when the blueprint is in the picker's catalog. Loadout entries that are not (filtered out of the
	/// blueprint pool, or from a mod that is no longer installed) stay saved, so they come back with their
	/// blueprint, but are neither shown, counted nor handed out.
	/// </summary>
	public static bool IsShown(int id)
	{
		return !ApplianceRegistry.IsReady || ApplianceRegistry.GetEntry(id) != null;
	}

	/// <summary>Blueprints in the loadout this player sees that are shown (and so handed out).</summary>
	public static int ShownTotal => Current.Items.Where((KeyValuePair<int, int> p) => IsShown(p.Key)).Sum((KeyValuePair<int, int> p) => p.Value);

	/// <summary>Saved blueprints that are not in the catalog right now.</summary>
	public static int HiddenTotal => Current.Total - ShownTotal;

	/// <summary>Host: what a new run receives, in the order they were added: the shown entries of the host's loadout.</summary>
	internal static IEnumerable<KeyValuePair<int, int>> ToProvide()
	{
		ApplianceRegistry.EnsureCurrent();
		return Local.Items.Where((KeyValuePair<int, int> p) => IsShown(p.Key)).ToList();
	}

	// ---------------------------------------------------------------- self-test hooks

	internal static string SavedText => PlayerPrefs.GetString(PrefsKey, "");

	/// <summary>Forgets the in-memory copy so the next read comes from PlayerPrefs.</summary>
	internal static void ReloadFromPrefs()
	{
		_local = null;
		Changed?.Invoke();
	}

	internal static void RestoreSaved(string text)
	{
		_local = LoadoutList.Parse(text);
		Save();
		_broadcastPending = true;
		Changed?.Invoke();
	}
}
