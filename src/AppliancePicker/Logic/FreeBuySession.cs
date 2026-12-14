using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AppliancePicker.Logic;

/// <summary>Request ops of the shared night shop (PickerRequest.Op; Id = appliance or machine, Count = delta / flag).</summary>
public static class FreeBuyOps
{
	/// <summary>Cart: Count more copies of Id (1 when Count is 0).</summary>
	public const string Add = "fb_add";

	/// <summary>Cart: one copy of Id less.</summary>
	public const string Decrement = "fb_dec";

	/// <summary>Cart: every copy of Id out.</summary>
	public const string Remove = "fb_remove";

	public const string Clear = "fb_clear";

	/// <summary>Machine Id (InputSourceIdentifier) is ready (Count = 1) or not (Count = 0).</summary>
	public const string Ready = "fb_ready";

	/// <summary>Only send the state back.</summary>
	public const string Get = "fb_get";

	/// <summary>Opens a shop session on a night that has none (a run loaded at night).</summary>
	public const string Open = "fb_open";

	public static bool IsOp(string op)
	{
		return op != null && op.StartsWith("fb_", StringComparison.Ordinal);
	}
}

/// <summary>
/// The shared night shop as every player sees it (host-authoritative, broadcast over the request channel).
/// <see cref="Machines" /> are InputSourceIdentifier values: one per game instance (local co-op players share one).
/// </summary>
public sealed class FreeBuyState
{
	public const string Prefix = "fbs1;";

	/// <summary>Session number (0: no session tonight).</summary>
	public int Session;

	/// <summary>Bumps with every change of this session.</summary>
	public int Version;

	public int Day;

	/// <summary>The host's option (NightShopMode as int).</summary>
	public int Mode;

	/// <summary>Shopping in progress.</summary>
	public bool Open;

	/// <summary>Everyone was ready: the letters are at the door, the window closes.</summary>
	public bool Done;

	/// <summary>The game shows a popup / card choice first: no ready yet (the catalog can still change).</summary>
	public bool Blocked;

	/// <summary>No session tonight, but one can be opened (a run loaded at night in free-purchase mode).</summary>
	public bool CanStart;

	/// <summary>The random shop prices card: the letters get random prices.</summary>
	public bool RandomPrices;

	/// <summary>Letters spawned when the session was done.</summary>
	public int Spawned;

	public List<int> Catalog = new List<int>();

	/// <summary>Letter price of each catalog entry (same order).</summary>
	public List<int> Prices = new List<int>();

	public List<KeyValuePair<int, int>> Cart = new List<KeyValuePair<int, int>>();

	public List<int> Present = new List<int>();

	public List<int> Ready = new List<int>();

	public int CartCount(int id)
	{
		foreach (KeyValuePair<int, int> item in Cart)
		{
			if (item.Key == id)
			{
				return item.Value;
			}
		}
		return 0;
	}

	public int CartTotal => Cart.Sum((KeyValuePair<int, int> p) => p.Value);

	public int Price(int id)
	{
		int index = Catalog.IndexOf(id);
		return (index >= 0 && index < Prices.Count) ? Prices[index] : 0;
	}

	public int TotalPrice => Cart.Sum((KeyValuePair<int, int> p) => Price(p.Key) * p.Value);

	public bool IsReady(int machine)
	{
		return Ready.Contains(machine);
	}

	public int ReadyCount => Present.Count((int m) => Ready.Contains(m));

	/// <summary>True when <paramref name="other" /> is a later state of the same or of a newer session.</summary>
	public bool IsNewerThan(FreeBuyState other)
	{
		if (other == null)
		{
			return true;
		}
		if (Session != other.Session)
		{
			return true;
		}
		return Version >= other.Version;
	}

	public string Encode()
	{
		StringBuilder sb = new StringBuilder(Prefix);
		Put(sb, "s", I(Session));
		Put(sb, "v", I(Version));
		Put(sb, "d", I(Day));
		Put(sb, "m", I(Mode));
		Put(sb, "f", I((Open ? 1 : 0) | (Done ? 2 : 0) | (Blocked ? 4 : 0) | (CanStart ? 8 : 0) | (RandomPrices ? 16 : 0)));
		Put(sb, "n", I(Spawned));
		Put(sb, "c", string.Join(",", Catalog.Select(I).ToArray()));
		Put(sb, "p", string.Join(",", Prices.Select(I).ToArray()));
		Put(sb, "k", string.Join(",", Cart.Select((KeyValuePair<int, int> p) => I(p.Key) + ":" + I(p.Value)).ToArray()));
		Put(sb, "o", string.Join(",", Present.Select(I).ToArray()));
		Put(sb, "r", string.Join(",", Ready.Select(I).ToArray()));
		return sb.ToString();
	}

	public static bool TryDecode(string text, out FreeBuyState state)
	{
		state = null;
		if (string.IsNullOrEmpty(text) || !text.StartsWith(Prefix, StringComparison.Ordinal))
		{
			return false;
		}
		Dictionary<string, string> map = new Dictionary<string, string>();
		foreach (string part in text.Substring(Prefix.Length).Split(';'))
		{
			int eq = part.IndexOf('=');
			if (eq > 0)
			{
				map[part.Substring(0, eq)] = part.Substring(eq + 1);
			}
		}
		if (!map.ContainsKey("s") || !map.ContainsKey("v"))
		{
			return false;
		}
		int flags = ToInt(Get(map, "f"));
		state = new FreeBuyState
		{
			Session = ToInt(Get(map, "s")),
			Version = ToInt(Get(map, "v")),
			Day = ToInt(Get(map, "d")),
			Mode = ToInt(Get(map, "m")),
			Open = (flags & 1) != 0,
			Done = (flags & 2) != 0,
			Blocked = (flags & 4) != 0,
			CanStart = (flags & 8) != 0,
			RandomPrices = (flags & 16) != 0,
			Spawned = ToInt(Get(map, "n")),
			Catalog = Ints(Get(map, "c")),
			Prices = Ints(Get(map, "p")),
			Present = Ints(Get(map, "o")),
			Ready = Ints(Get(map, "r"))
		};
		foreach (string pair in Split(Get(map, "k")))
		{
			int colon = pair.IndexOf(':');
			if (colon > 0)
			{
				int id = ToInt(pair.Substring(0, colon));
				int count = ToInt(pair.Substring(colon + 1));
				if (id != 0 && count > 0)
				{
					state.Cart.Add(new KeyValuePair<int, int>(id, count));
				}
			}
		}
		return true;
	}

	private static void Put(StringBuilder sb, string key, string value)
	{
		if (sb.Length > Prefix.Length)
		{
			sb.Append(';');
		}
		sb.Append(key).Append('=').Append(value);
	}

	private static string Get(Dictionary<string, string> map, string key)
	{
		return map.TryGetValue(key, out var value) ? value : "";
	}

	private static IEnumerable<string> Split(string text)
	{
		return (text ?? "").Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
	}

	private static List<int> Ints(string text)
	{
		return Split(text).Select(ToInt).ToList();
	}

	private static string I(int v)
	{
		return v.ToString(CultureInfo.InvariantCulture);
	}

	private static int ToInt(string s)
	{
		return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;
	}
}

/// <summary>
/// Host side of one night's shared shop: one cart for everyone, a ready flag per machine. Any cart change clears
/// every ready flag (everybody agrees to the final cart). Players joining / leaving update <see cref="Present" />;
/// the ready set only counts present machines, so a player who leaves never blocks the others and a player who
/// joins has to be ready too. Pure (verified offline, tests/OfflineTests/FreeBuyTests.cs).
/// </summary>
public sealed class FreeBuySession
{
	private readonly SortedSet<int> _ready = new SortedSet<int>();

	private readonly SortedSet<int> _present = new SortedSet<int>();

	private List<int> _catalog = new List<int>();

	private List<int> _prices = new List<int>();

	public FreeBuySession(int id, int day)
	{
		Id = id;
		Day = day;
		Open = true;
	}

	public int Id { get; }

	public int Day { get; }

	public bool Open { get; private set; }

	public bool Done { get; private set; }

	public bool Blocked { get; private set; }

	public bool RandomPrices { get; private set; }

	public int Spawned { get; private set; }

	public int Version { get; private set; }

	public FreeBuyCart Cart { get; } = new FreeBuyCart();

	public IReadOnlyCollection<int> Present => _present;

	public IReadOnlyCollection<int> Ready => _ready;

	public IReadOnlyList<int> Catalog => _catalog;

	/// <summary>Every present machine is ready (and at least one is present).</summary>
	public bool AllReady => Open && !Done && !Blocked && _present.Count > 0 && _present.All(_ready.Contains);

	private void Changed()
	{
		Version++;
	}

	private void CartChanged()
	{
		_ready.Clear();
		Changed();
	}

	public bool Offers(int id)
	{
		return _catalog.Contains(id);
	}

	public int Price(int id)
	{
		int index = _catalog.IndexOf(id);
		return (index >= 0 && index < _prices.Count) ? _prices[index] : 0;
	}

	/// <summary>Tonight's catalog (and letter prices). Cart entries that are no longer offered are dropped. True when anything changed.</summary>
	public bool SetCatalog(IList<int> ids, IList<int> prices, bool randomPrices)
	{
		List<int> newIds = (ids ?? new List<int>()).ToList();
		List<int> newPrices = (prices ?? new List<int>()).ToList();
		if (newIds.SequenceEqual(_catalog) && newPrices.SequenceEqual(_prices) && randomPrices == RandomPrices)
		{
			return false;
		}
		_catalog = newIds;
		_prices = newPrices;
		RandomPrices = randomPrices;
		HashSet<int> offered = new HashSet<int>(newIds);
		if (Cart.RemoveWhere((int id) => !offered.Contains(id)) > 0)
		{
			CartChanged();
		}
		else
		{
			Changed();
		}
		return true;
	}

	public bool SetBlocked(bool blocked)
	{
		if (blocked == Blocked)
		{
			return false;
		}
		Blocked = blocked;
		if (blocked)
		{
			_ready.Clear();
		}
		Changed();
		return true;
	}

	/// <summary>The machines in the game now. Ready flags of machines that left are dropped. True when anything changed.</summary>
	public bool SetPresent(IEnumerable<int> machines)
	{
		SortedSet<int> now = new SortedSet<int>(machines ?? Enumerable.Empty<int>());
		if (now.SetEquals(_present))
		{
			return false;
		}
		_present.Clear();
		_present.UnionWith(now);
		_ready.IntersectWith(_present);
		Changed();
		return true;
	}

	/// <summary>Applies one request. Returns false when nothing changed (closed session, unknown item, limits).</summary>
	public bool Apply(string op, int id, int count)
	{
		if (!Open || Done)
		{
			return false;
		}
		switch (op)
		{
		case FreeBuyOps.Add:
		{
			if (!Offers(id))
			{
				return false;
			}
			int n = Math.Max(1, count);
			int added = 0;
			for (int i = 0; i < n && Cart.Add(id); i++)
			{
				added++;
			}
			if (added > 0)
			{
				CartChanged();
			}
			return added > 0;
		}
		case FreeBuyOps.Decrement:
			if (Cart.Decrement(id))
			{
				CartChanged();
				return true;
			}
			return false;
		case FreeBuyOps.Remove:
			if (Cart.Remove(id) > 0)
			{
				CartChanged();
				return true;
			}
			return false;
		case FreeBuyOps.Clear:
			if (!Cart.IsEmpty)
			{
				Cart.Clear();
				CartChanged();
				return true;
			}
			return false;
		case FreeBuyOps.Ready:
			return SetReady(id, count != 0);
		default:
			return false;
		}
	}

	/// <summary>Only present machines can be ready, and not while the game shows a popup / card choice first.</summary>
	public bool SetReady(int machine, bool ready)
	{
		if (!Open || Done || !_present.Contains(machine) || (ready && Blocked))
		{
			return false;
		}
		bool changed = ready ? _ready.Add(machine) : _ready.Remove(machine);
		if (changed)
		{
			Changed();
		}
		return changed;
	}

	/// <summary>Everyone was ready and the letters were spawned: the session is over.</summary>
	public void Finish(int spawned)
	{
		Spawned = spawned;
		Done = true;
		Open = false;
		Changed();
	}

	/// <summary>The night ended (or the restaurant was left) before everyone was ready: nothing is spawned.</summary>
	public void Discard()
	{
		Open = false;
		Changed();
	}

	public FreeBuyState Snapshot(int mode)
	{
		return new FreeBuyState
		{
			Session = Id,
			Version = Version,
			Day = Day,
			Mode = mode,
			Open = Open,
			Done = Done,
			Blocked = Blocked,
			RandomPrices = RandomPrices,
			Spawned = Spawned,
			Catalog = _catalog.ToList(),
			Prices = _prices.ToList(),
			Cart = Cart.Items,
			Present = _present.ToList(),
			Ready = _ready.ToList()
		};
	}
}
