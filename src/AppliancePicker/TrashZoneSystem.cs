using Kitchen;
using KitchenData;
using KitchenMods;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace AppliancePicker;

public class TrashZoneSystem : GenericSystemBase, IModSystem
{
	private EntityQuery _appliances;

	protected override void Initialise()
	{
		base.Initialise();
		_appliances = GetEntityQuery(new QueryHelper().All(typeof(CAppliance), typeof(CPosition)));
	}

	protected override void OnUpdate()
	{
		if (!TrashZone.DeleteRequested)
		{
			return;
		}
		TrashZone.DeleteRequested = false;
		if (!TrashZone.IsSet)
		{
			return;
		}
		if (!ApplianceRegistry.IsReady)
		{
			ApplianceRegistry.Build();
		}
		int num = 0;
		NativeArray<Entity> nativeArray = _appliances.ToEntityArray(Allocator.Temp);
		foreach (Entity item in nativeArray)
		{
			CPosition componentData = base.EntityManager.GetComponentData<CPosition>(item);
			Vector3 worldPosition = new Vector3(componentData.Position.x, componentData.Position.y, componentData.Position.z);
			if (!TrashZone.Contains(worldPosition))
			{
				continue;
			}
			Appliance anyByID = ApplianceRegistry.GetAnyByID(base.EntityManager.GetComponentData<CAppliance>(item).ID);
			if (!(anyByID == null) && !anyByID.PreventSale && !anyByID.IsNonInteractive)
			{
				if (NativeMenu.IsRefundEnabled)
				{
					num += anyByID.PurchaseCost;
				}
				base.EntityManager.DestroyEntity(item);
			}
		}
		nativeArray.Dispose();
		if (num > 0)
		{
			SMoney singleton = GetSingleton<SMoney>();
			singleton.Amount += num;
			SetSingleton(singleton);
		}
	}
}
