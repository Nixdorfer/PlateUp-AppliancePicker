using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AppliancePicker.Logic;

/// <summary>
/// The starting loadout: how many free copies of each blueprint (appliance or decor ID) a new run starts with.
/// Keeps the order in which entries were first added. Pure, so it can be tested offline.
/// Text form: "id:count,id:count" (invariant culture).
/// </summary>
public sealed class LoadoutList
{
	/// <summary>Most copies of one blueprint.</summary>
	public const int MaxPerEntry = 20;

	/// <summary>Most blueprints in the whole loadout.</summary>
	public const int MaxTotal = 100;

	private readonly List<int> _order = new List<int>();

	private readonly Dictionary<int, int> _counts = new Dictionary<int, int>();

	public int Total { get; private set; }

	public int Distinct => _order.Count;

	/// <summary>(id, count) in the order entries were added.</summary>
	public IEnumerable<KeyValuePair<int, int>> Items => _order.Select((int id) => new KeyValuePair<int, int>(id, _counts[id]));

	public int Count(int id)
	{
		return _counts.TryGetValue(id, out var n) ? n : 0;
	}

	/// <summary>Sets the count of one blueprint (clamped to the limits; 0 removes it). Returns the count now stored.</summary>
	public int Set(int id, int count)
	{
		int old = Count(id);
		int limit = Math.Min(MaxPerEntry, MaxTotal - (Total - old));
		int now = Math.Max(0, Math.Min(count, limit));
		if (now == old)
		{
			return now;
		}
		if (now == 0)
		{
			_counts.Remove(id);
			_order.Remove(id);
		}
		else
		{
			if (old == 0)
			{
				_order.Add(id);
			}
			_counts[id] = now;
		}
		Total += now - old;
		return now;
	}

	/// <summary>Adds <paramref name="delta" /> copies (negative removes). Returns how much the count actually changed.</summary>
	public int Add(int id, int delta)
	{
		int old = Count(id);
		return Set(id, old + delta) - old;
	}

	public void Clear()
	{
		_order.Clear();
		_counts.Clear();
		Total = 0;
	}

	public LoadoutList Copy()
	{
		return Parse(Encode());
	}

	public bool SameAs(LoadoutList other)
	{
		return other != null && Encode() == other.Encode();
	}

	public string Encode()
	{
		StringBuilder sb = new StringBuilder();
		foreach (int id in _order)
		{
			if (sb.Length > 0)
			{
				sb.Append(',');
			}
			sb.Append(id.ToString(CultureInfo.InvariantCulture)).Append(':').Append(_counts[id].ToString(CultureInfo.InvariantCulture));
		}
		return sb.ToString();
	}

	/// <summary>Reads the text form; malformed parts are skipped and the limits applied.</summary>
	public static LoadoutList Parse(string text)
	{
		LoadoutList list = new LoadoutList();
		foreach (string part in (text ?? "").Split(','))
		{
			int colon = part.IndexOf(':');
			if (colon > 0 && int.TryParse(part.Substring(0, colon).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && int.TryParse(part.Substring(colon + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) && id != 0)
			{
				list.Add(id, count);
			}
		}
		return list;
	}
}
