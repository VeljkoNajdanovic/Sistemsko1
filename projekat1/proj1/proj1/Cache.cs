using System;
using System.Collections.Concurrent;

namespace MovieSearchServer
{
    public class Cache
    {
        private class Entry { public string Value; public DateTime ExpiresAt; }
        private readonly ConcurrentDictionary<string, Entry> _map = new ConcurrentDictionary<string, Entry>();
        private readonly TimeSpan _ttl;

        public Cache(TimeSpan ttl) { _ttl = ttl; }

        public bool TryGet(string key, out string value)
        {
            value = null;
            if (_map.TryGetValue(key, out var e))
            {
                if (DateTime.UtcNow <= e.ExpiresAt)
                {
                    value = e.Value;
                    return true;
                }
                _map.TryRemove(key, out _);
            }
            return false;
        }

        public void Put(string key, string value)
        {
            _map[key] = new Entry { Value = value, ExpiresAt = DateTime.UtcNow.Add(_ttl) };
        }
    }
}
