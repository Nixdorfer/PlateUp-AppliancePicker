using System;
using System.Collections.Generic;

namespace AppliancePicker.Logic;

/// <summary>
/// Free tiles for the starting loadout, one item per tile. First the game's post tiles (the two rows in front of
/// the restaurant, which already leave the door lane and the reroll / practice / nameplate tiles alone; or inside
/// with the "letters inside" option), then, only when those run out, free floor tiles inside the restaurant (what
/// the game itself uses with "letters inside"). Nothing is ever stacked: when every tile is taken,
/// <see cref="TryNext" /> says so. With reserveFirst the first free post tile is left for the game's booking desk
/// letter, which arrives one frame later. Pure (tile type and key are supplied), so it can be tested offline.
/// </summary>
public sealed class TilePicker<T>
{
	private readonly List<T> _tiles;

	private readonly Func<IEnumerable<T>> _inside;

	private readonly Func<T, bool> _isFree;

	private readonly Func<T, (int x, int z)> _key;

	private readonly HashSet<(int x, int z)> _used = new HashSet<(int x, int z)>();

	private bool _insideAdded;

	private bool _reserve;

	private int _next;

	public TilePicker(IEnumerable<T> postTiles, Func<IEnumerable<T>> insideTiles, Func<T, bool> isFree, Func<T, (int x, int z)> key, bool reserveFirst)
	{
		_tiles = (postTiles == null) ? new List<T>() : new List<T>(postTiles);
		_inside = insideTiles;
		_isFree = isFree;
		_key = key;
		_reserve = reserveFirst;
	}

	/// <summary>True when the inside tiles had to be used.</summary>
	public bool UsedInside => _insideAdded;

	public bool TryNext(out T tile)
	{
		while (true)
		{
			while (_next < _tiles.Count)
			{
				tile = _tiles[_next++];
				if (!_isFree(tile) || !_used.Add(_key(tile)))
				{
					continue;
				}
				if (_reserve)
				{
					_reserve = false;
					continue;
				}
				return true;
			}
			if (_insideAdded || _inside == null)
			{
				tile = default(T);
				return false;
			}
			_insideAdded = true;
			IEnumerable<T> inside = _inside();
			if (inside != null)
			{
				_tiles.AddRange(inside);
			}
		}
	}
}
