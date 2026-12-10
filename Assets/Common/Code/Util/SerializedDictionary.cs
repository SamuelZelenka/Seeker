using System;
using System.Collections.Generic;
using UnityEngine;

// Unity cannot serialize Dictionary. This stores the pairs in two lists and
// rebuilds the lookup after deserialization.
[Serializable]
public class SerializedDictionary<TKey, TValue> : ISerializationCallbackReceiver
{
	[SerializeField]
	List<TKey> _keys = new List<TKey>();

	[SerializeField]
	List<TValue> _values = new List<TValue>();

	Dictionary<TKey, TValue> _lookup = new Dictionary<TKey, TValue>();

	public TValue this[TKey key]
	{
		get
		{
			RebuildIfNeeded();
			return _lookup[key];
		}
	}

	public bool TryGetValue(TKey key, out TValue value)
	{
		RebuildIfNeeded();
		return _lookup.TryGetValue(key, out value);
	}

	public void OnBeforeSerialize()
	{
	}

	public void OnAfterDeserialize()
	{
		_lookup = new Dictionary<TKey, TValue>();
		int count = Math.Min(_keys.Count, _values.Count);
		for (int i = 0; i < count; i++)
		{
			TKey key = _keys[i];
			if (key is null || _lookup.ContainsKey(key))
				continue;

			_lookup.Add(key, _values[i]);
		}
	}

	void RebuildIfNeeded()
	{
		if (_lookup == null)
			OnAfterDeserialize();
	}
}
