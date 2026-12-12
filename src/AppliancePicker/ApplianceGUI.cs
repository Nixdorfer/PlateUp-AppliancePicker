using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Kitchen;
using KitchenData;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Font = UnityEngine.Font;

namespace AppliancePicker;

/// <summary>
/// F6 picker window (Unity UI).
/// Header: Free / Original Price toggle · search box · close.
/// Left: All, Favourites and the pause-menu categories. Right: a grid of blueprint cards with
/// the appliance's picture and its in-game name. While searching, only "All" is available.
/// </summary>
public class ApplianceGUI : MonoBehaviour
{
	private sealed class Card
	{
		public Appliance Appliance;

		public GameObject Root;

		public RawImage Icon;

		public Text Placeholder;

		public Text Name;

		public Text Star;

		public bool Rendered;
	}

	private sealed class SideItem
	{
		public int Index;

		public string Label;

		public Button Button;

		public Image Background;

		public Text Text;
	}

	private const int AllIndex = -2;

	private const int FavouritesIndex = -1;

	private const float Width = 1160f;

	private const float Height = 660f;

	private static readonly Color Panel = new Color(0.1f, 0.08f, 0.2f, 0.98f);

	private static readonly Color Dark = new Color(0.05f, 0.04f, 0.11f, 0.98f);

	private static readonly Color Blueprint = new Color(0.12f, 0.3f, 0.58f, 1f);

	private static readonly Color BlueprintPaper = new Color(0.17f, 0.38f, 0.7f, 1f);

	private static readonly Color Lime = new Color(0.55f, 0.75f, 0.18f, 1f);

	private static readonly Color Orange = new Color(0.86f, 0.5f, 0.16f, 1f);

	private static readonly Color Gold = new Color(1f, 0.82f, 0.25f, 1f);

	private static readonly Color Muted = new Color(1f, 1f, 1f, 0.35f);

	private Font _font;

	private GameObject _root;

	private InputField _search;

	private Image _priceBackground;

	private Text _priceText;

	private Text _status;

	private Text _placeholder;

	private ScrollRect _gridScroll;

	private RectTransform _gridContent;

	private RectTransform _sideContent;

	private readonly List<Card> _cards = new List<Card>();

	private readonly List<SideItem> _side = new List<SideItem>();

	private readonly Queue<Card> _pictureQueue = new Queue<Card>();

	private int _selected = AllIndex;

	private int _visibleCount;

	private string _query = "";

	private string _statusMessage = "";

	private float _statusUntil;

	private Locale _builtForLocale;

	private bool _savedCursorVisible;

	private CursorLockMode _savedCursorLock;

	/// <summary>True while the picker is open (kept for compatibility with the old IMGUI window).</summary>
	public static bool IsSearchFocused => Main.ShowMenu;

	private void Update()
	{
		try
		{
			InputBlocker.Ensure();
			if (Input.GetKeyDown(KeyCode.F6))
			{
				SetOpen(!Main.ShowMenu);
			}
			else if (Main.ShowMenu && Input.GetKeyDown(KeyCode.Escape))
			{
				SetOpen(open: false);
			}
			else if (!Main.ShowMenu && _root != null && _root.activeSelf)
			{
				SetOpen(open: false);
			}
			if (Main.ShowMenu)
			{
				Cursor.visible = true;
				Cursor.lockState = CursorLockMode.None;
				RenderPictures();
				UpdateStatus();
			}
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogError("[Dory's Appliance Picker] " + ex);
		}
	}

	private void SetOpen(bool open)
	{
		if (open)
		{
			Open();
		}
		else
		{
			Close();
		}
	}

	private void Open()
	{
		ApplianceRegistry.Build();
		if (_root != null && _builtForLocale != Localisation.CurrentLocale)
		{
			UnityEngine.Object.Destroy(_root);
			_root = null;
			_cards.Clear();
			_side.Clear();
		}
		if (_root == null)
		{
			BuildWindow();
		}
		if (ApplianceRegistry.IsReady && !_cards.Select((Card c) => c.Appliance.ID).SequenceEqual(ApplianceRegistry.All.Select((Appliance a) => a.ID)))
		{
			BuildCards();
		}
		EnsureEventSystem();
		_savedCursorVisible = Cursor.visible;
		_savedCursorLock = Cursor.lockState;
		Input.imeCompositionMode = IMECompositionMode.On;
		Main.ShowMenu = true;
		_root.SetActive(value: true);
		RefreshPrice();
		Refresh(resetScroll: true);
		_search.ActivateInputField();
		EventSystem.current?.SetSelectedGameObject(_search.gameObject);
	}

	private void Close()
	{
		bool wasOpen = Main.ShowMenu || (_root != null && _root.activeSelf);
		Main.ShowMenu = false;
		if (!wasOpen)
		{
			return;
		}
		InputBlocker.NotifyClosed();
		if (_root != null)
		{
			GameObject selected = EventSystem.current?.currentSelectedGameObject;
			if (selected != null && selected.transform.IsChildOf(_root.transform))
			{
				EventSystem.current.SetSelectedGameObject(null);
			}
			_root.SetActive(value: false);
		}
		Input.imeCompositionMode = IMECompositionMode.Auto;
		Cursor.visible = _savedCursorVisible;
		Cursor.lockState = _savedCursorLock;
	}

	private static void EnsureEventSystem()
	{
		if (EventSystem.current == null)
		{
			GameObject gameObject = new GameObject("DorysAppliancePickerEvents", typeof(EventSystem), typeof(StandaloneInputModule));
			gameObject.GetComponent<EventSystem>().sendNavigationEvents = false;
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
		}
	}

	/// <summary>An OS font that covers both Latin and CJK text, so translated names never show as boxes.</summary>
	private static Font LoadFont()
	{
		try
		{
			Font font = Font.CreateDynamicFontFromOSFont(new string[8] { "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Source Han Sans SC", "SimHei", "Segoe UI", "Arial" }, 16);
			if (font != null)
			{
				return font;
			}
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("[Dory's Appliance Picker] OS font unavailable: " + ex.Message);
		}
		return Resources.GetBuiltinResource<Font>("Arial.ttf");
	}

	private void BuildWindow()
	{
		_builtForLocale = Localisation.CurrentLocale;
		if (_font == null)
		{
			_font = LoadFont();
		}
		_root = new GameObject("DorysAppliancePickerWindow", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		UnityEngine.Object.DontDestroyOnLoad(_root);
		Canvas canvas = _root.GetComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 32000;
		CanvasScaler scaler = _root.GetComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1280f, 720f);
		scaler.matchWidthOrHeight = 0.5f;
		RectTransform shade = Box(_root.transform, "Shade", new Color(0f, 0f, 0f, 0.55f)).GetComponent<RectTransform>();
		shade.anchorMin = Vector2.zero;
		shade.anchorMax = Vector2.one;
		shade.offsetMin = Vector2.zero;
		shade.offsetMax = Vector2.zero;
		GameObject window = Box(_root.transform, "Window", Panel);
		RectTransform windowRect = window.GetComponent<RectTransform>();
		windowRect.anchorMin = windowRect.anchorMax = new Vector2(0.5f, 0.5f);
		windowRect.pivot = new Vector2(0.5f, 0.5f);
		windowRect.sizeDelta = new Vector2(Width, Height);
		windowRect.anchoredPosition = Vector2.zero;
		Transform w = window.transform;
		Place(Box(w, "Header", Dark), 0f, 0f, Width, 64f);
		Button price = MakeButton(w, "Price", 16f, 10f, 200f, 44f, Lime, out _priceText, 17);
		_priceBackground = price.GetComponent<Image>();
		price.onClick.AddListener(TogglePrice);
		_search = MakeSearchField(w, (Width - 520f) / 2f, 10f, 520f, 44f);
		_search.onValueChanged.AddListener(delegate
		{
			Refresh(resetScroll: true);
		});
		Text closeText;
		Button close = MakeButton(w, "Close", Width - 60f, 10f, 44f, 44f, new Color(0.55f, 0.16f, 0.2f, 1f), out closeText, 24);
		closeText.text = "×";
		close.onClick.AddListener(Close);
		Place(Box(w, "HeaderLine", Lime), 0f, 64f, Width, 3f);
		ScrollRect sideScroll = MakeScroll(w, "Sidebar", 16f, 78f, 200f, 534f, out _sideContent);
		sideScroll.GetComponent<Image>().color = Dark;
		VerticalLayoutGroup list = _sideContent.gameObject.AddComponent<VerticalLayoutGroup>();
		list.spacing = 6f;
		list.padding = new RectOffset(4, 4, 4, 4);
		list.childControlHeight = true;
		list.childControlWidth = true;
		list.childForceExpandHeight = false;
		list.childForceExpandWidth = true;
		_sideContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		_gridScroll = MakeScroll(w, "Grid", 228f, 78f, 916f, 534f, out _gridContent);
		_gridScroll.GetComponent<Image>().color = new Color(0.07f, 0.06f, 0.15f, 1f);
		GridLayoutGroup grid = _gridContent.gameObject.AddComponent<GridLayoutGroup>();
		grid.cellSize = new Vector2(138f, 172f);
		grid.spacing = new Vector2(10f, 10f);
		grid.padding = new RectOffset(10, 10, 10, 10);
		grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
		grid.constraintCount = 6;
		_gridContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		_status = MakeText(w, "Status", 20f, 620f, Width - 40f, 32f, 16, TextAnchor.MiddleLeft);
		AddSideItem(AllIndex, L10n.T("All"));
		AddSideItem(FavouritesIndex, L10n.T("★ Favourites"));
		for (int i = 0; i <= NativeMenu.Categories.Length; i++)
		{
			AddSideItem(i, (i < NativeMenu.Categories.Length) ? L10n.T(NativeMenu.Categories[i].label) : L10n.T("Other"));
		}
		_root.SetActive(value: false);
	}

	private void AddSideItem(int index, string label)
	{
		GameObject gameObject = Box(_sideContent, "Category", Blueprint);
		gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
		Button button = gameObject.AddComponent<Button>();
		ColorBlock colors = button.colors;
		colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
		colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.45f);
		button.colors = colors;
		SideItem item = new SideItem
		{
			Index = index,
			Label = label,
			Button = button,
			Background = gameObject.GetComponent<Image>(),
			Text = MakeText(gameObject.transform, "Label", 12f, 0f, 176f, 40f, 17, TextAnchor.MiddleLeft)
		};
		item.Text.horizontalOverflow = HorizontalWrapMode.Wrap;
		item.Text.resizeTextForBestFit = true;
		item.Text.resizeTextMinSize = 11;
		item.Text.resizeTextMaxSize = 17;
		button.onClick.AddListener(delegate
		{
			Select(item.Index);
		});
		_side.Add(item);
	}

	private void BuildCards()
	{
		foreach (Card card in _cards)
		{
			UnityEngine.Object.Destroy(card.Root);
		}
		_cards.Clear();
		_pictureQueue.Clear();
		foreach (Appliance appliance in ApplianceRegistry.All)
		{
			_cards.Add(MakeCard(appliance));
		}
	}

	private Card MakeCard(Appliance appliance)
	{
		GameObject gameObject = Box(_gridContent, "Appliance " + appliance.ID, Blueprint);
		Button button = gameObject.AddComponent<Button>();
		ColorBlock colors = button.colors;
		colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
		colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
		button.colors = colors;
		Place(Box(gameObject.transform, "Paper", BlueprintPaper), 9f, 8f, 120f, 116f).GetComponent<Image>().raycastTarget = false;
		GameObject iconObject = new GameObject("Picture", typeof(RectTransform), typeof(RawImage));
		iconObject.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Place(iconObject, 13f, 10f, 112f, 112f);
		RawImage icon = iconObject.GetComponent<RawImage>();
		icon.raycastTarget = false;
		icon.color = new Color(1f, 1f, 1f, 0f);
		Text placeholder = MakeText(gameObject.transform, "Loading", 9f, 8f, 120f, 116f, 14, TextAnchor.MiddleCenter);
		placeholder.text = "…";
		placeholder.color = Muted;
		Text name = MakeText(gameObject.transform, "Name", 4f, 126f, 130f, 44f, 15, TextAnchor.MiddleCenter);
		name.text = ApplianceRegistry.GetDisplayName(appliance);
		name.resizeTextForBestFit = true;
		name.resizeTextMinSize = 10;
		name.resizeTextMaxSize = 15;
		Text starText;
		Button star = MakeButton(gameObject.transform, "Favourite", 106f, 4f, 28f, 28f, new Color(0f, 0f, 0f, 0.35f), out starText, 18);
		Card card = new Card
		{
			Appliance = appliance,
			Root = gameObject,
			Icon = icon,
			Placeholder = placeholder,
			Name = name,
			Star = starText
		};
		UpdateStar(card);
		star.onClick.AddListener(delegate
		{
			ApplianceRegistry.ToggleFavourite(card.Appliance);
			UpdateStar(card);
			if (_selected == FavouritesIndex)
			{
				Refresh(resetScroll: false);
			}
			else
			{
				UpdateSidebar();
			}
		});
		button.onClick.AddListener(delegate
		{
			Spawn(card.Appliance);
		});
		return card;
	}

	private static void UpdateStar(Card card)
	{
		bool favourite = ApplianceRegistry.IsFavourite(card.Appliance);
		card.Star.text = (favourite ? "★" : "☆");
		card.Star.color = (favourite ? Gold : Color.white);
	}

	private void Spawn(Appliance appliance)
	{
		string name = ApplianceRegistry.GetDisplayName(appliance);
		try
		{
			NativeMenu.Spawn(appliance);
			ShowStatus(NativeMenu.SpawnAtOriginalPrice ? L10n.F("Spawned: {0} (price {1})", name, appliance.PurchaseCost) : L10n.F("Spawned: {0} (free)", name));
		}
		catch (Exception ex)
		{
			ShowStatus(L10n.F("Failed to spawn {0}: {1}", name, ex.Message));
			UnityEngine.Debug.LogError("[Dory's Appliance Picker] Failed to spawn " + ApplianceRegistry.GetName(appliance) + ": " + ex);
		}
	}

	private void Select(int index)
	{
		if (_query.Length > 0 && index != AllIndex)
		{
			return;
		}
		_selected = index;
		Refresh(resetScroll: true);
	}

	private bool InCategory(Appliance appliance, int index)
	{
		switch (index)
		{
		case AllIndex:
			return true;
		case FavouritesIndex:
			return ApplianceRegistry.IsFavourite(appliance);
		default:
			if (index < NativeMenu.Categories.Length)
			{
				return (appliance.ShoppingTags & NativeMenu.Categories[index].tag) != 0;
			}
			return NativeMenu.Categories.All(((ShoppingTags tag, string label) c) => (appliance.ShoppingTags & c.tag) == 0);
		}
	}

	private void Refresh(bool resetScroll)
	{
		if (_search == null)
		{
			return;
		}
		_query = _search.text.Trim();
		if (_query.Length > 0)
		{
			_selected = AllIndex;
		}
		_pictureQueue.Clear();
		_visibleCount = 0;
		foreach (Card card in _cards)
		{
			bool visible = ApplianceRegistry.MatchesSearch(card.Appliance, _query) && InCategory(card.Appliance, _selected);
			card.Root.SetActive(visible);
			if (visible)
			{
				_visibleCount++;
				if (!card.Rendered)
				{
					_pictureQueue.Enqueue(card);
				}
			}
		}
		foreach (Card card in _cards)
		{
			if (!card.Rendered && !card.Root.activeSelf)
			{
				_pictureQueue.Enqueue(card);
			}
		}
		UpdateSidebar();
		if (resetScroll)
		{
			Canvas.ForceUpdateCanvases();
			_gridScroll.verticalNormalizedPosition = 1f;
		}
	}

	private void UpdateSidebar()
	{
		bool searching = _query.Length > 0;
		foreach (SideItem item in _side)
		{
			int count = ApplianceRegistry.All.Count((Appliance a) => InCategory(a, item.Index));
			item.Text.text = item.Label + "  (" + count + ")";
			item.Button.interactable = !searching || item.Index == AllIndex;
			item.Background.color = ((item.Index == _selected) ? Lime : Blueprint);
			item.Text.color = (item.Button.interactable ? Color.white : Muted);
			item.Button.gameObject.SetActive(item.Index < 0 || count > 0);
		}
	}

	private void RefreshPrice()
	{
		bool originalPrice = NativeMenu.SpawnAtOriginalPrice;
		_priceText.text = (originalPrice ? L10n.T("Spawn: Original Price") : L10n.T("Spawn: Free"));
		_priceBackground.color = (originalPrice ? Orange : Lime);
	}

	private void TogglePrice()
	{
		NativeMenu.SetSpawnAtOriginalPrice(!NativeMenu.SpawnAtOriginalPrice);
		RefreshPrice();
		ShowStatus(NativeMenu.SpawnAtOriginalPrice ? L10n.T("Now spawning at original price") : L10n.T("Now spawning for free"));
	}

	private void ShowStatus(string message)
	{
		_statusMessage = message;
		_statusUntil = Time.unscaledTime + 3f;
	}

	private void UpdateStatus()
	{
		if (!ApplianceRegistry.IsReady)
		{
			_status.text = L10n.T("Appliance list not loaded yet") + (string.IsNullOrEmpty(ApplianceRegistry.LastError) ? "" : (": " + ApplianceRegistry.LastError));
			return;
		}
		string text = ((_query.Length > 0) ? L10n.F("{0} results for \"{1}\"", _visibleCount, _query) : L10n.F("Showing {0} / {1} appliances", _visibleCount, ApplianceRegistry.All.Count));
		text = text + "   ·   " + L10n.T("Click a blueprint to spawn · ☆ favourite · F6 / Esc to close");
		if (Time.unscaledTime < _statusUntil)
		{
			text = _statusMessage + "      " + text;
		}
		_status.text = text;
	}

	/// <summary>Renders blueprint pictures a few at a time (about 8 ms per frame) so opening the window never stalls.</summary>
	private void RenderPictures()
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		while (_pictureQueue.Count > 0 && stopwatch.ElapsedMilliseconds < 8)
		{
			Card card = _pictureQueue.Dequeue();
			if (card.Rendered)
			{
				continue;
			}
			card.Rendered = true;
			try
			{
				Texture2D picture = ((card.Appliance.Prefab != null) ? PrefabSnapshot.GetApplianceSnapshot(card.Appliance.Prefab) : null);
				if (picture != null)
				{
					card.Icon.texture = picture;
					card.Icon.color = Color.white;
					card.Placeholder.text = "";
				}
				else
				{
					card.Placeholder.text = L10n.T("No preview");
				}
			}
			catch (Exception ex)
			{
				card.Placeholder.text = L10n.T("No preview");
				UnityEngine.Debug.LogWarning("[Dory's Appliance Picker] No picture for " + ApplianceRegistry.GetName(card.Appliance) + ": " + ex.Message);
			}
		}
	}

	private static GameObject Box(Transform parent, string name, Color colour)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.GetComponent<Image>().color = colour;
		return gameObject;
	}

	private static GameObject Place(GameObject gameObject, float x, float y, float width, float height)
	{
		RectTransform rect = gameObject.GetComponent<RectTransform>();
		rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
		rect.pivot = new Vector2(0f, 1f);
		rect.anchoredPosition = new Vector2(x, 0f - y);
		rect.sizeDelta = new Vector2(width, height);
		return gameObject;
	}

	private Text MakeText(Transform parent, string name, float x, float y, float width, float height, int size, TextAnchor anchor)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Text));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		Place(gameObject, x, y, width, height);
		Text text = gameObject.GetComponent<Text>();
		text.font = _font;
		text.fontSize = size;
		text.alignment = anchor;
		text.color = Color.white;
		text.horizontalOverflow = HorizontalWrapMode.Wrap;
		text.verticalOverflow = VerticalWrapMode.Truncate;
		text.raycastTarget = false;
		return text;
	}

	private Button MakeButton(Transform parent, string name, float x, float y, float width, float height, Color colour, out Text label, int size)
	{
		GameObject gameObject = Place(Box(parent, name, colour), x, y, width, height);
		Button button = gameObject.AddComponent<Button>();
		ColorBlock colors = button.colors;
		colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
		button.colors = colors;
		label = MakeText(gameObject.transform, "Label", 0f, 0f, width, height, size, TextAnchor.MiddleCenter);
		return button;
	}

	private InputField MakeSearchField(Transform parent, float x, float y, float width, float height)
	{
		GameObject gameObject = Place(Box(parent, "Search", new Color(1f, 1f, 1f, 0.95f)), x, y, width, height);
		Text text = MakeText(gameObject.transform, "Text", 14f, 0f, width - 28f, height, 19, TextAnchor.MiddleLeft);
		text.color = new Color(0.08f, 0.07f, 0.16f, 1f);
		text.supportRichText = false;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		_placeholder = MakeText(gameObject.transform, "Placeholder", 14f, 0f, width - 28f, height, 17, TextAnchor.MiddleLeft);
		_placeholder.text = L10n.T("Search appliances…");
		_placeholder.color = new Color(0.3f, 0.3f, 0.4f, 0.75f);
		_placeholder.fontStyle = FontStyle.Italic;
		InputField field = gameObject.AddComponent<InputField>();
		field.textComponent = text;
		field.placeholder = _placeholder;
		field.lineType = InputField.LineType.SingleLine;
		field.caretColor = text.color;
		field.caretWidth = 2;
		field.customCaretColor = true;
		return field;
	}

	private static ScrollRect MakeScroll(Transform parent, string name, float x, float y, float width, float height, out RectTransform content)
	{
		GameObject gameObject = Place(Box(parent, name, Color.clear), x, y, width, height);
		gameObject.AddComponent<RectMask2D>();
		ScrollRect scroll = gameObject.AddComponent<ScrollRect>();
		GameObject contentObject = new GameObject("Content", typeof(RectTransform));
		contentObject.transform.SetParent(gameObject.transform, worldPositionStays: false);
		content = contentObject.GetComponent<RectTransform>();
		content.anchorMin = new Vector2(0f, 1f);
		content.anchorMax = new Vector2(1f, 1f);
		content.pivot = new Vector2(0.5f, 1f);
		content.anchoredPosition = Vector2.zero;
		content.sizeDelta = Vector2.zero;
		scroll.content = content;
		scroll.viewport = gameObject.GetComponent<RectTransform>();
		scroll.horizontal = false;
		scroll.vertical = true;
		scroll.movementType = ScrollRect.MovementType.Clamped;
		scroll.scrollSensitivity = 40f;
		return scroll;
	}
}
