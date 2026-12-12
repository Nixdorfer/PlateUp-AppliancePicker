using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using AppliancePicker.Logic;

namespace OfflineTests;

/// <summary>
/// Offline checks of the catalog rules, rich text and channel codec.
/// Usage: dotnet run --project tests/OfflineTests -- [path to appliances-dump.json] [--list]
/// The dump (written by an in-game dumper) has one object per appliance with its asset name, en/zh info,
/// ShoppingTags, flags, upgrades and properties, plus the Decor objects.
/// </summary>
public static class Program
{
	private static int _fail;

	private static void Check(string name, bool ok, string detail = "")
	{
		if (!ok)
		{
			_fail++;
		}
		Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (detail.Length > 0 ? " — " + detail : ""));
	}

	// The dump has no Enchantments / card effects; these are the items reached through them in-game.
	private static readonly HashSet<string> ReachedOutsideTheDump = new HashSet<string>
	{
		"Cauldron", "Magic Mirror", "Illusion Wall", "Levitation Station", "Instant Wand Stand", "Magic Broom Bucket", "Pickling Station",
		"Pouch of Holding Stand", "Ghost Clipboard", "Ghost Knife", "Ghost Rolling Pin", "Ghost Scrubber", "Magic Spring", "Poison Apple Tree",
		"Self-Cleaning Plate Stack", "Vanishing Circle", "Table - Sharing Cauldron", "Table - Permanent Consumables", "Enchanting Desk",
		"Ordering Terminal - Fast Food", "Levitation Belt"
	};

	public static int Main(string[] args)
	{
		Console.OutputEncoding = System.Text.Encoding.UTF8;
		string path = args.FirstOrDefault((string a) => !a.StartsWith("--")) ?? "D:/Proj/research-v2/appliances-dump.json";
		bool list = args.Contains("--list");
		PureTests();
		if (!File.Exists(path))
		{
			Console.WriteLine("SKIP dump tests — no dump at " + path);
			return _fail == 0 ? 0 : 1;
		}
		using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
		List<JsonElement> appliances = doc.RootElement.GetProperty("appliances").EnumerateArray().ToList();
		Dictionary<string, int> idOf = new Dictionary<string, int>();
		foreach (JsonElement a in appliances)
		{
			idOf.TryAdd(a.GetProperty("asset").GetString(), a.GetProperty("ID").GetInt32());
		}
		IEnumerable<int> roots = appliances.Where((JsonElement a) => a.GetProperty("IsPurchasable").GetBoolean() || a.GetProperty("IsPurchasableAsUpgrade").GetBoolean() || a.GetProperty("IsAnUpgrade").GetBoolean() || ReachedOutsideTheDump.Contains(a.GetProperty("asset").GetString())).Select((JsonElement a) => a.GetProperty("ID").GetInt32());
		Dictionary<int, JsonElement> byId = appliances.ToDictionary((JsonElement a) => a.GetProperty("ID").GetInt32());
		HashSet<int> reachable = CatalogRules.Closure(roots, (int id) => byId[id].GetProperty("Upgrades").EnumerateArray().Select((JsonElement u) => u.GetString()).Where(idOf.ContainsKey).Select((string u) => idOf[u]));
		List<(ApplianceFacts facts, string zh)> all = appliances.Select((JsonElement a) => (Facts(a, reachable), a.GetProperty("zh").GetProperty("Name").GetString())).ToList();
		Dictionary<string, List<string>> hidden = new Dictionary<string, List<string>>();
		Dictionary<string, List<string>> categories = new Dictionary<string, List<string>>();
		foreach (var (facts, zh) in all)
		{
			string reason = CatalogRules.HiddenReason(facts);
			if (reason != null)
			{
				if (!hidden.ContainsKey(reason))
				{
					hidden[reason] = new List<string>();
				}
				hidden[reason].Add(facts.AssetName);
				continue;
			}
			string key = CatalogRules.CategoryKey(CatalogRules.Classify(facts, out var series), series);
			if (!categories.ContainsKey(key))
			{
				categories[key] = new List<string>();
			}
			categories[key].Add(zh + "[" + facts.AssetName + "]");
		}
		foreach (KeyValuePair<string, List<string>> c in categories.OrderBy((KeyValuePair<string, List<string>> c) => c.Key))
		{
			Console.WriteLine("INFO " + c.Key + " = " + c.Value.Count + (list ? ": " + string.Join(", ", c.Value) : ""));
		}
		foreach (KeyValuePair<string, List<string>> h in hidden.OrderBy((KeyValuePair<string, List<string>> h) => h.Key))
		{
			Console.WriteLine("INFO hidden " + h.Key + " = " + h.Value.Count + (list || h.Key == "cosmetic" ? ": " + string.Join(", ", h.Value) : ""));
		}
		// Numbers from the research simulation (appliances.md §5) on the same dump.
		Dictionary<string, int> expected = new Dictionary<string, int>
		{
			["Ingredients"] = 55,
			["Kitchen"] = 69,
			["Automation"] = 20,
			["Dining"] = 29,
			["Research"] = 7,
			["Series:Exclusive"] = 7,
			["Series:Affordable"] = 7,
			["Series:Charming"] = 6,
			["Series:Formal"] = 6,
			["Series:Refined"] = 7,
			["OtherDecor"] = 2
		};
		foreach (KeyValuePair<string, int> e in expected)
		{
			int n = categories.TryGetValue(e.Key, out var l) ? l.Count : 0;
			Check("count " + e.Key, n == e.Value, n + " (expected " + e.Value + ")");
		}
		Check("only known categories", categories.Keys.All(expected.ContainsKey), string.Join(",", categories.Keys));
		foreach (bool chinese in new[] { true, false })
		{
			List<NameCandidate> names = all.Where((x) => CatalogRules.IsVisible(x.facts)).Select((x) => new NameCandidate
			{
				Id = x.facts.Id,
				Display = chinese && !string.IsNullOrWhiteSpace(x.zh) ? x.zh : x.facts.EnglishName,
				English = x.facts.EnglishName,
				Asset = x.facts.AssetName.StartsWith("Source - ") ? x.facts.AssetName.Substring(9) : x.facts.AssetName
			}).ToList();
			string lang = chinese ? "zh" : "en";
			int before = names.GroupBy((NameCandidate n) => n.Display.Trim()).Count((IGrouping<string, NameCandidate> g) => g.Count() > 1);
			Dictionary<int, string> labels = NameDisambiguator.Labels(names);
			List<string> clashes = labels.Values.GroupBy((string v) => v).Where((IGrouping<string, string> g) => g.Count() > 1).Select((IGrouping<string, string> g) => g.Key).ToList();
			Check("names unique after disambiguation (" + lang + ")", clashes.Count == 0 && labels.Count == names.Count, string.Join(", ", clashes));
			Console.WriteLine("INFO " + lang + ": " + before + " shared names -> " + string.Join(", ", names.Where((NameCandidate n) => labels[n.Id] != n.Display.Trim()).Select((NameCandidate n) => labels[n.Id])));
			if (chinese)
			{
				int strawberry = idOf.TryGetValue("Source - Strawberry", out var s) ? s : 0;
				int corn = idOf.TryGetValue("Source - Corn", out var c) ? c : 0;
				Check("Strawberry crate no longer looks like Corn (zh)", labels.ContainsKey(strawberry) && labels.ContainsKey(corn) && labels[strawberry] != labels[corn], (labels.TryGetValue(strawberry, out var ls) ? ls : "?") + " / " + (labels.TryGetValue(corn, out var lc) ? lc : "?"));
			}
		}
		Expect(all, "Hob", "Kitchen");
		Expect(all, "Belt", "Automation");
		Expect(all, "Painting", "OtherDecor");
		Expect(all, "Formal Vase", "Series:Formal");
		Expect(all, "Source - Flour", "Ingredients");
		Expect(all, "Blueprint Cabinet", "Research");
		Expect(all, "Floor Protector", "Kitchen");
		Expect(all, "Mixer", "Kitchen");
		Expect(all, "Combiner", "Automation");
		Expect(all, "Teleporter", "Automation");
		Check("all visible have an English name", all.Where((x) => CatalogRules.IsVisible(x.facts)).All((x) => x.facts.EnglishName.Trim().Length > 0));
		List<string> cosmetic = hidden.TryGetValue("cosmetic", out var cl) ? cl : new List<string>();
		Check("seasonal cosmetics hidden", cosmetic.Count >= 10 && cosmetic.Any((string n) => n.Contains("Christmas") || n.Contains("Pumpkin") || n.Contains("Bunting")), cosmetic.Count.ToString());
		Check("no visible decoration without effect", all.Where((x) => CatalogRules.IsVisible(x.facts)).All((x) => !CatalogRules.IsPureCosmetic(x.facts)));
		List<JsonElement> decors = doc.RootElement.GetProperty("decors").EnumerateArray().ToList();
		List<JsonElement> shown = decors.Where((JsonElement d) => CatalogRules.IsDecorVisible(d.GetProperty("IsAvailable").GetBoolean(), true, true)).ToList();
		Check("decors shown (wallpaper + floor)", shown.Count == 47 && shown.Any((JsonElement d) => d.GetProperty("Type").GetString() == "Floor") && shown.Any((JsonElement d) => d.GetProperty("Type").GetString() == "Wallpaper"), shown.Count.ToString());
		List<string> untranslated = shown.Select((JsonElement d) => d.GetProperty("asset").GetString()).Where((string a) => !DecorNames.HasChinese(a)).ToList();
		Check("every decor has a Chinese name", untranslated.Count == 0, string.Join(", ", untranslated));
		Check("decor display names", DecorNames.Display("Floor - Tiles - Hex", isFloor: true, chinese: false) == "Floor: Tiles - Hex" && DecorNames.Display("Wallpaper - Damask", isFloor: false, chinese: true) == "墙纸：大马士革纹");
		Console.WriteLine(_fail == 0 ? "ALL PASS" : ("FAILURES: " + _fail));
		return _fail == 0 ? 0 : 1;
	}

	private static void Expect(List<(ApplianceFacts facts, string zh)> all, string asset, string key)
	{
		ApplianceFacts f = all.Select((x) => x.facts).FirstOrDefault((ApplianceFacts x) => x.AssetName == asset);
		string actual = (f == null) ? "missing" : (CatalogRules.HiddenReason(f) ?? CatalogRules.CategoryKey(CatalogRules.Classify(f, out var s), s));
		Check(asset + " -> " + key, actual == key, actual);
	}

	private static ApplianceFacts Facts(JsonElement a, HashSet<int> reachable)
	{
		int id = a.GetProperty("ID").GetInt32();
		string en = a.GetProperty("en").GetProperty("Name").GetString() ?? "";
		ApplianceFacts f = new ApplianceFacts
		{
			Id = id,
			AssetName = a.GetProperty("asset").GetString(),
			EnglishName = en,
			RuntimeName = en.Length > 0 ? en : "Appliance",
			HasPrefab = a.GetProperty("HasPrefab").GetBoolean(),
			IsNonInteractive = a.GetProperty("IsNonInteractive").GetBoolean(),
			PreventSale = a.GetProperty("PreventSale").GetBoolean(),
			IsPlant = a.GetProperty("asset").GetString().StartsWith("Plant -"),
			Reachable = reachable.Contains(id),
			ProcessCount = a.GetProperty("Processes").GetArrayLength(),
			HasEffectType = a.GetProperty("EffectType").ValueKind == JsonValueKind.String,
			ThemeRequired = a.GetProperty("ThemeRequired").GetString(),
			Layer = a.GetProperty("Layer").GetString()
		};
		foreach (string tag in a.GetProperty("ShoppingTags").GetString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
		{
			if (tag != "None")
			{
				f.ShoppingTags.Add(tag);
			}
		}
		foreach (JsonElement p in a.GetProperty("Properties").EnumerateArray())
		{
			string type = p.GetProperty("type").GetString();
			f.Properties.Add(type);
			if (type == "CGivesDecoration")
			{
				JsonElement data = p.GetProperty("data");
				JsonElement values = data.TryGetProperty("DecorationValues", out var v) ? v : data;
				foreach (JsonProperty value in values.EnumerateObject())
				{
					f.Decoration.Add(new KeyValuePair<string, int>(value.Name, value.Value.GetInt32()));
				}
			}
		}
		return f;
	}

	private static void PureTests()
	{
		PickerRequest r = new PickerRequest
		{
			Op = "spawn",
			RequestId = "a|b=c%d%7C",
			PlayerId = -5,
			Id = int.MinValue,
			Paid = true,
			X = 1.1f,
			Y = -0f,
			Z = 1e-7f,
			Size = 3f,
			Refund = true
		};
		bool ok = ChannelCodec.TryDecodeRequest(ChannelCodec.Encode(r), out var b);
		Check("codec request round trip", ok && b.Op == r.Op && b.RequestId == r.RequestId && b.PlayerId == -5 && b.Id == int.MinValue && b.Paid && b.X == 1.1f && b.Z == 1e-7f && b.Size == 3f && b.Refund, ChannelCodec.Encode(r));
		Check("codec result round trip", ChannelCodec.TryDecodeResult(ChannelCodec.Encode(new PickerResult { RequestId = "x", Ok = true, Message = "50%|=" }), out var res) && res.Ok && res.Message == "50%|=");
		Check("codec rejects foreign text", !ChannelCodec.TryDecodeRequest("My Restaurant", out _) && !ChannelCodec.TryDecodeResult("ACH_SOMETHING", out _));
		Check("codec request is not a result", !ChannelCodec.TryDecodeResult(ChannelCodec.Encode(r), out _));
		Check("codec tolerates missing keys", ChannelCodec.TryDecodeRequest("apcn1|k=req|op=spawn", out var m) && m.Id == 0 && !m.Paid);
		Check("rich text: sprite to label", RichText.ToUiText("1x <sprite name=\"cook\">", chinese: true) == "1x [烹饪]", RichText.ToUiText("1x <sprite name=\"cook\">", chinese: true));
		Check("rich text: TMP tags removed, UI tags kept", RichText.ToUiText("<nobr><b>Hot</b></nobr> <align=center>x</align>", chinese: false) == "<b>Hot</b> x");
		Check("rich text: size tag kept", RichText.ToUiText("<size=12>a</size>", chinese: false) == "<size=12>a</size>");
		List<DetailRow> rows = new List<DetailRow>
		{
			DetailRow.Of(DetailKind.Title, "Hob"),
			DetailRow.Of(DetailKind.Description, "Cooks things!"),
			DetailRow.Of(DetailKind.Tag, "1x <sprite name=\"cook\">"),
			new DetailRow { Kind = DetailKind.Section, Title = "Calm", Body = "Double", Range = "<sprite name=\"range\"> Room" },
			DetailRow.Of(DetailKind.Price, "Price: 20")
		};
		string plain = RichText.Plain(RichText.Compose(rows, textMeshPro: false, chinese: false), chinese: false);
		Check("compose (UI text)", plain.Contains("Hob") && plain.Contains("• 1x [Cook]") && plain.Contains("[Range] Room") && plain.Contains("Price: 20"), plain.Replace("\n", " / "));
		Dictionary<int, string> dl = NameDisambiguator.Labels(new[]
		{
			new NameCandidate { Id = 1, Display = "托盘架", English = "Cookie Tray", Asset = "Cookie Tray" },
			new NameCandidate { Id = 2, Display = "托盘架", English = "Cupcake Tray", Asset = "Cupcake Tray" },
			new NameCandidate { Id = 3, Display = "锅", English = "Pot", Asset = "Pot" },
			new NameCandidate { Id = 4, Display = "Neon Sign", English = "Neon Sign", Asset = "Neon Sign" },
			new NameCandidate { Id = 5, Display = "Neon Sign", English = "Neon Sign", Asset = "Neon Sign - Coffee" },
			new NameCandidate { Id = 6, Display = "Rug", English = "Rug", Asset = "Rug" },
			new NameCandidate { Id = 7, Display = "Rug", English = "Rug", Asset = "Rug" }
		});
		Check("disambiguate: English qualifier", dl[1] == "托盘架 (Cookie Tray)" && dl[2] == "托盘架 (Cupcake Tray)" && dl[3] == "锅", string.Join(" | ", dl.Values));
		Check("disambiguate: asset qualifier, plain when equal", dl[4] == "Neon Sign" && dl[5] == "Neon Sign (Neon Sign - Coffee)", dl[4] + " | " + dl[5]);
		Check("disambiguate: ID as last resort", dl[6] == "Rug (#6)" && dl[7] == "Rug (#7)", dl[6] + " | " + dl[7]);
		string tmp = RichText.Compose(rows, textMeshPro: true, chinese: false);

		Check("compose (TMP keeps sprites)", tmp.Contains("<sprite name=\"cook\">"));
	}
}
