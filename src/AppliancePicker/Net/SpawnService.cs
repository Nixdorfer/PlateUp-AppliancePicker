using System;
using System.Collections.Generic;
using AppliancePicker.Logic;
using Kitchen;
using KitchenData;
using KitchenLib.Utils;
using Unity.Entities;
using UnityEngine;

namespace AppliancePicker.Net;

/// <summary>
/// One entry point for spawning, used by the F6 window, the pause menu and the self-test.
/// Host and single player spawn directly, exactly like the original mod; a client sends a request to the host.
/// </summary>
public static class SpawnService
{
	public enum Outcome
	{
		Spawned,
		Requested,
		NoChannel,
		Failed
	}

	private sealed class Pending
	{
		public string Name;

		public bool Paid;

		public int Price;

		public float Time;
	}

	private static readonly Dictionary<string, Pending> _pending = new Dictionary<string, Pending>();

	private static bool _subscribed;

	/// <summary>A host answer to one of this player's requests: (ok, message for the status line).</summary>
	public static event Action<bool, string> RequestFinished;

	/// <summary>Spawns a blueprint (appliance) or a wallpaper / floor roll (decor) at the local player.</summary>
	public static Outcome Spawn(PickerEntry entry, bool originalPrice, out string error)
	{
		error = "";
		if (PickerNet.IsClient)
		{
			EnsureSubscribed();
			PickerRequest request = new PickerRequest
			{
				Op = entry.IsDecor ? PickerRequest.OpDecor : PickerRequest.OpSpawn,
				RequestId = PickerNet.NewRequestId(),
				PlayerId = PlayerUpdatePatch.LocalPlayerId,
				Id = entry.Id,
				Paid = originalPrice,
				X = PlayerUpdatePatch.LocalPlayerPosition.x,
				Y = PlayerUpdatePatch.LocalPlayerPosition.y,
				Z = PlayerUpdatePatch.LocalPlayerPosition.z
			};
			if (!PickerChannelView.Send(request))
			{
				return Outcome.NoChannel;
			}
			Forget();
			_pending[request.RequestId] = new Pending
			{
				Name = ApplianceRegistry.GetDisplayName(entry),
				Paid = originalPrice && !entry.IsDecor,
				Price = (entry.Appliance != null) ? entry.Appliance.PurchaseCost : 0,
				Time = UnityEngine.Time.unscaledTime
			};
			return Outcome.Requested;
		}
		try
		{
			if (entry.Appliance != null)
			{
				float priceModifier = originalPrice ? 1f : 0f;
				int forcePrice = originalPrice ? entry.Appliance.PurchaseCost : 0;
				SpawnUtils.SpawnApplianceBlueprintAtPosition(entry.Appliance.ID, PlayerUpdatePatch.LocalPlayerPosition, priceModifier, forcePrice);
			}
			else
			{
				SpawnDecor(EntityUtils.GetEntityManager(), entry.Decor, PlayerUpdatePatch.LocalPlayerPosition);
			}
			return Outcome.Spawned;
		}
		catch (Exception ex)
		{
			error = ex.Message;
			Debug.LogError("[Dory's Appliance Picker] Failed to spawn " + ApplianceRegistry.GetDisplayName(entry) + ": " + ex);
			return Outcome.Failed;
		}
	}

	/// <summary>Sends a trash-zone deletion to the host (clients only; the host deletes locally).</summary>
	public static Outcome RequestTrash(Vector3 corner, float size, bool refund)
	{
		EnsureSubscribed();
		PickerRequest request = new PickerRequest
		{
			Op = PickerRequest.OpTrash,
			RequestId = PickerNet.NewRequestId(),
			PlayerId = PlayerUpdatePatch.LocalPlayerId,
			X = corner.x,
			Y = corner.y,
			Z = corner.z,
			Size = size,
			Refund = refund
		};
		if (!PickerChannelView.Send(request))
		{
			return Outcome.NoChannel;
		}
		_pending[request.RequestId] = new Pending
		{
			Name = "",
			Time = UnityEngine.Time.unscaledTime
		};
		return Outcome.Requested;
	}

	/// <summary>Host side of a spawn request: a blueprint letter or a decor roll at <paramref name="position" />.</summary>
	public static string ExecuteSpawn(EntityManager em, int id, Vector3 position, bool paid)
	{
		if (!ApplianceRegistry.IsReady)
		{
			ApplianceRegistry.Build();
		}
		PickerEntry entry = ApplianceRegistry.GetEntry(id);
		if (entry == null)
		{
			throw new InvalidOperationException("not spawnable: " + id);
		}
		if (entry.Appliance != null)
		{
			PostHelpers.CreateBlueprintLetter(em, position, entry.Appliance.ID, paid ? 1f : 0f, paid ? entry.Appliance.PurchaseCost : 0);
		}
		else
		{
			SpawnDecor(em, entry.Decor, position);
		}
		return id.ToString();
	}

	/// <summary>Same components as the shop's wallpaper / floor delivery (HandleNewShop.AddDecorationItem), but kept after the day starts.</summary>
	public static Entity SpawnDecor(EntityManager em, Decor decor, Vector3 position)
	{
		Entity entity = em.CreateEntity();
		em.AddComponentData(entity, new CCreateAppliance
		{
			ID = decor.ApplicatorAppliance.ID
		});
		em.AddComponentData(entity, new CPosition(position));
		em.AddComponentData(entity, new CApplyDecor
		{
			ID = decor.ID,
			Type = decor.Type
		});
		em.AddComponentData(entity, new CDrawApplianceUsing
		{
			DrawApplianceID = decor.ID
		});
		return entity;
	}

	private static void EnsureSubscribed()
	{
		if (!_subscribed)
		{
			_subscribed = true;
			PickerChannelView.ResultReceived += OnResult;
		}
	}

	/// <summary>Drops requests the host never answered (e.g. it left), so the table can't grow forever.</summary>
	private static void Forget()
	{
		if (_pending.Count < 32)
		{
			return;
		}
		List<string> old = new List<string>();
		foreach (KeyValuePair<string, Pending> pair in _pending)
		{
			if (UnityEngine.Time.unscaledTime - pair.Value.Time > 60f)
			{
				old.Add(pair.Key);
			}
		}
		foreach (string key in old)
		{
			_pending.Remove(key);
		}
	}

	private static void OnResult(PickerResult result)
	{
		if (!_pending.TryGetValue(result.RequestId, out var pending))
		{
			return;
		}
		_pending.Remove(result.RequestId);
		string message;
		if (!result.Ok)
		{
			message = L10n.F("Host could not spawn {0}: {1}", pending.Name, result.Message);
		}
		else if (pending.Name.Length == 0)
		{
			message = L10n.T("Host cleared the trash zone");
		}
		else
		{
			message = pending.Paid ? L10n.F("Spawned: {0} (price {1})", pending.Name, pending.Price) : L10n.F("Spawned: {0} (free)", pending.Name);
		}
		RequestFinished?.Invoke(result.Ok, message);
	}
}
