using System;
using System.Collections.Generic;
using System.Linq;

namespace AppliancePicker.Logic;

/// <summary>One picker card's names, as input for <see cref="NameDisambiguator" />.</summary>
public struct NameCandidate
{
	public int Id;

	/// <summary>Name in the current language (what the card shows).</summary>
	public string Display;

	/// <summary>English name.</summary>
	public string English;

	/// <summary>Asset name (without "Source - ").</summary>
	public string Asset;
}

/// <summary>
/// The game gives several appliances the same name (six "托盘架" in Chinese, two "Neon Sign" in English, and
/// "Source - Strawberry" is called "玉米" like Corn). Names shared by several cards get a qualifier so every card
/// can be told apart: the English name when that tells them apart, else the asset name, else the ID.
/// </summary>
public static class NameDisambiguator
{
	public static Dictionary<int, string> Labels(IEnumerable<NameCandidate> items)
	{
		List<NameCandidate> list = items.ToList();
		Dictionary<int, string> labels = new Dictionary<int, string>();
		foreach (IGrouping<string, NameCandidate> group in list.GroupBy((NameCandidate c) => Norm(c.Display)))
		{
			List<NameCandidate> same = group.ToList();
			if (same.Count == 1)
			{
				labels[same[0].Id] = (same[0].Display ?? "").Trim();
				continue;
			}
			foreach (NameCandidate c in same)
			{
				string display = (c.Display ?? "").Trim();
				string qualifier = Pick(same, c, (NameCandidate x) => x.English) ?? Pick(same, c, (NameCandidate x) => x.Asset);
				if (qualifier == null)
				{
					labels[c.Id] = display + " (#" + c.Id + ")";
				}
				else if (Norm(qualifier) == Norm(display))
				{
					labels[c.Id] = display;
				}
				else
				{
					labels[c.Id] = display + " (" + qualifier + ")";
				}
			}
		}
		// Mixed qualifiers can still collide in odd data; the ID always settles it.
		foreach (IGrouping<string, KeyValuePair<int, string>> clash in labels.ToList().GroupBy((KeyValuePair<int, string> p) => Norm(p.Value)).Where((IGrouping<string, KeyValuePair<int, string>> g) => g.Count() > 1))
		{
			foreach (KeyValuePair<int, string> pair in clash)
			{
				labels[pair.Key] = pair.Value + " #" + pair.Key;
			}
		}
		return labels;
	}

	/// <summary>The candidate's qualifier when it is non-empty and unique within its group, else null.</summary>
	private static string Pick(List<NameCandidate> group, NameCandidate c, Func<NameCandidate, string> field)
	{
		string value = (field(c) ?? "").Trim();
		if (value.Length == 0)
		{
			return null;
		}
		string key = Norm(value);
		return (group.Count((NameCandidate x) => Norm(field(x)) == key) == 1) ? value : null;
	}

	private static string Norm(string s)
	{
		return (s ?? "").Trim().ToLowerInvariant();
	}
}
