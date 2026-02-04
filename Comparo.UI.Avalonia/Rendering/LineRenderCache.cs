using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Comparo.UI.Common.Rendering
{
    public class LineRenderCache<TKey, TValue> where TKey : notnull
    {
        private readonly ConcurrentDictionary<TKey, LinkedListNode<CacheItem>> _cache;
        private readonly LinkedList<CacheItem> _lruList;
        private readonly object _lock = new object();
        private int _maxSize;

        private class CacheItem
        {
            public TKey Key { get; }
            public TValue Value { get; }

            public CacheItem(TKey key, TValue value)
            {
                Key = key;
                Value = value;
            }
        }

        public LineRenderCache(int maxSize)
        {
            if (maxSize <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxSize), "Max size must be greater than zero");

            _maxSize = maxSize;
            _cache = new ConcurrentDictionary<TKey, LinkedListNode<CacheItem>>();
            _lruList = new LinkedList<CacheItem>();
        }

        public int MaxSize
        {
            get => _maxSize;
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Max size must be greater than zero");

                _maxSize = value;

                lock (_lock)
                {
                    while (_lruList.Count > _maxSize)
                    {
                        EvictOldest();
                    }
                }
            }
        }

        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _lruList.Count;
                }
            }
        }

        public TValue GetOrAdd(TKey key, Func<TKey, TValue> factory)
        {
            if (_cache.TryGetValue(key, out var node))
            {
                lock (_lock)
                {
                    try
                    {
                        _lruList.Remove(node);
                    }
                    catch
                    {
                    }
                    _lruList.AddFirst(node);
                    return node.Value.Value;
                }
            }

            var value = factory(key);
            var cacheItem = new CacheItem(key, value);
            var newNode = new LinkedListNode<CacheItem>(cacheItem);

            lock (_lock)
            {
                if (_cache.TryGetValue(key, out var existingNode))
                {
                    try
                    {
                        _lruList.Remove(existingNode);
                    }
                    catch
                    {
                    }
                }

                _lruList.AddFirst(newNode);
                _cache[key] = newNode;

                while (_lruList.Count > _maxSize)
                {
                    EvictOldest();
                }
            }

            return value;
        }

        public void Clear()
        {
            lock (_lock)
            {
                _lruList.Clear();
                _cache.Clear();
            }
        }

        public void EvictOldest()
        {
            lock (_lock)
            {
                if (_lruList.Last != null)
                {
                    var lastNode = _lruList.Last;
                    _lruList.RemoveLast();
                    _cache.TryRemove(lastNode.Value.Key, out _);
                }
            }
        }
    }
}
