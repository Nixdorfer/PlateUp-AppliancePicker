using System;
using System.Collections.Generic;
using System.Linq;
using KitchenData;
using KitchenLib.Utils;
using UnityEngine;

namespace AppliancePicker;

public class ApplianceGUI : MonoBehaviour
{
	private const float WindowWidth = 420f;

	private const float WindowHeight = 520f;

	private const string SearchControlName = "AppliancePickerSearch";

	private Texture2D _bgTex;

	private GUIStyle _winStyle;

	private bool _stylesReady;

	private string _search = "";

	private bool _favouritesOnly;

	private Vector2 _scroll;

	private string _statusMessage = "";

	private float _statusTimer;

	private int _focusAttemptsRemaining;

	public static bool IsSearchFocused { get; private set; }

	private void EnsureStyles()
	{
		if (!_stylesReady)
		{
			_bgTex = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false);
			_bgTex.SetPixel(0, 0, new Color(0.08f, 0.08f, 0.08f, 0.96f));
			_bgTex.Apply();
			_winStyle = new GUIStyle(GUI.skin.window);
			_winStyle.normal.background = _bgTex;
			_winStyle.onNormal.background = _bgTex;
			_winStyle.normal.textColor = Color.white;
			_stylesReady = true;
		}
	}

	private void OnGUI()
	{
		EnsureStyles();
		if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F6)
		{
			Main.ShowMenu = !Main.ShowMenu;
			Event.current.Use();
			if (Main.ShowMenu)
			{
				ApplianceRegistry.Build();
				if (!_favouritesOnly)
				{
					_focusAttemptsRemaining = 10;
				}
			}
		}
		if (Main.ShowMenu)
		{
			Rect clientRect = new Rect(20f, 20f, 420f, 520f);
			GUI.Window(9101, clientRect, DrawWindow, "Dory's Appliance Picker", _winStyle);
			if (_focusAttemptsRemaining > 0 && Event.current.type == EventType.Layout)
			{
				GUI.FocusWindow(9101);
				GUI.FocusControl("AppliancePickerSearch");
				_focusAttemptsRemaining--;
			}
		}
		else
		{
			IsSearchFocused = false;
		}
		if (_statusTimer > 0f)
		{
			_statusTimer -= Time.deltaTime;
			GUI.Label(new Rect(20f, 550f, 400f, 24f), _statusMessage);
		}
	}

	private void DrawWindow(int id)
	{
		GUILayout.Space(5f);
		if (GUILayout.Button("Close (or press F6)"))
		{
			Main.ShowMenu = false;
			GUI.DragWindow(new Rect(0f, 0f, 420f, 20f));
			return;
		}
		if (!ApplianceRegistry.IsReady)
		{
			GUILayout.Label("Appliance list not loaded yet.");
			if (!string.IsNullOrEmpty(ApplianceRegistry.LastError))
			{
				GUILayout.Label("Error: " + ApplianceRegistry.LastError);
			}
			if (GUILayout.Button("Load Appliance List"))
			{
				ApplianceRegistry.Build();
			}
			GUI.DragWindow(new Rect(0f, 0f, 420f, 20f));
			return;
		}
		GUILayout.BeginHorizontal();
		GUILayout.Label("Search:", GUILayout.Width(50f));
		GUI.SetNextControlName("AppliancePickerSearch");
		_search = GUILayout.TextField(_search);
		if (GUILayout.Button("X", GUILayout.Width(24f)))
		{
			_search = "";
			GUI.FocusControl("AppliancePickerSearch");
		}
		GUILayout.EndHorizontal();
		IsSearchFocused = GUI.GetNameOfFocusedControl() == "AppliancePickerSearch";
		_favouritesOnly = GUILayout.Toggle(_favouritesOnly, "★ Favourites only");
		GUILayout.Space(5f);
		GUILayout.Label(ApplianceRegistry.All.Count + " appliances loaded");
		GUILayout.Space(5f);
		_scroll = GUILayout.BeginScrollView(_scroll);
		List<Appliance> source = (string.IsNullOrEmpty(_search) ? ApplianceRegistry.All : ApplianceRegistry.All.Where((Appliance a) => ApplianceRegistry.GetName(a).ToLower().Contains(_search.ToLower())).ToList());
		if (_favouritesOnly)
		{
			source = source.Where((Appliance a) => ApplianceRegistry.IsFavourite(a)).ToList();
		}
		IOrderedEnumerable<Appliance> orderedEnumerable = source.OrderByDescending((Appliance a) => ApplianceRegistry.IsFavourite(a));
		foreach (Appliance item in orderedEnumerable)
		{
			GUILayout.BeginHorizontal();
			if (GUILayout.Button(ApplianceRegistry.IsFavourite(item) ? "★" : "☆", GUILayout.Width(24f)))
			{
				ApplianceRegistry.ToggleFavourite(item);
			}
			if (GUILayout.Button(ApplianceRegistry.GetName(item)))
			{
				SpawnAppliance(item);
			}
			GUILayout.EndHorizontal();
		}
		GUILayout.EndScrollView();
		GUI.DragWindow(new Rect(0f, 0f, 420f, 20f));
	}

	private void SpawnAppliance(Appliance appliance)
	{
		string text = ApplianceRegistry.GetName(appliance);
		try
		{
			float priceModifier = (NativeMenu.SpawnAtOriginalPrice ? 1f : 0f);
			int forcePrice = (NativeMenu.SpawnAtOriginalPrice ? appliance.PurchaseCost : 0);
			SpawnUtils.SpawnApplianceBlueprintAtPosition(appliance.ID, PlayerUpdatePatch.LocalPlayerPosition, priceModifier, forcePrice);
			_statusMessage = "Spawned: " + text;
		}
		catch (Exception ex)
		{
			_statusMessage = "Failed to spawn " + text + ": " + ex.Message;
		}
		_statusTimer = 3f;
	}
}
