
using System;
using System.Collections.Generic;
using System.Threading;

namespace GameLingo.Services
{
    public sealed class TranslationCacheService
    {
        private readonly int _capacity;

        private readonly Lock _lock = new();

        private readonly Dictionary<
            (string Text, string Source, string Target),
            LinkedListNode<CacheEntry>> _cache = new();

        private readonly LinkedList<CacheEntry> _lru = new();

        private const int MaxTextLength = 4096;

        private sealed record CacheEntry(
            (string Text, string Source, string Target) Key,
            string Translation
        );

        // Constructor
        public TranslationCacheService(int capacity = 5000)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
                capacity
            );

            _capacity = capacity;
        }

        // Search for an existing translation
        public bool TryGet(
            string text,
            string sourceLanguage,
            string targetLanguage,
            out string translation)
        {
            var key = CreateKey(
                text,
                sourceLanguage,
                targetLanguage
            );

            lock (_lock)
            {
                if (_cache.TryGetValue(key, out var node))
                {
                    // Move to the most recently used position
                    _lru.Remove(node);
                    _lru.AddFirst(node);

                    translation = node.Value.Translation;

                    return true;
                }

                translation = string.Empty;

                return false;
            }
        }

        // Store a translation
        public void Set(
            string text,
            string sourceLanguage,
            string targetLanguage,
            string translation)
        {
            if (string.IsNullOrWhiteSpace(text) ||
                string.IsNullOrWhiteSpace(translation) ||
                text.Length > MaxTextLength ||
                translation.Length > MaxTextLength)
            {
                return;
            }

            var key = CreateKey(
                text,
                sourceLanguage,
                targetLanguage
            );

            lock (_lock)
            {
                // Update existing translation
                if (_cache.TryGetValue(key, out var existing))
                {
                    existing.Value = new CacheEntry(
                        key,
                        translation
                    );

                    _lru.Remove(existing);
                    _lru.AddFirst(existing);

                    return;
                }

                // Remove least recently used translation
                if (_cache.Count >= _capacity)
                {
                    var oldest = _lru.Last;

                    if (oldest != null)
                    {
                        _cache.Remove(oldest.Value.Key);
                        _lru.RemoveLast();
                    }
                }

                // Add new translation
                var entry = new CacheEntry(
                    key,
                    translation
                );

                var node = _lru.AddFirst(entry);

                _cache[key] = node;
            }
        }

        // Number of cached translations
        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _cache.Count;
                }
            }
        }

        // Maximum number of entries
        public int Capacity => _capacity;

        // Clear all cached translations
        public void Clear()
        {
            lock (_lock)
            {
                _cache.Clear();
                _lru.Clear();
            }
        }

        // Generate a consistent cache key
        private static (
            string Text,
            string Source,
            string Target
        ) CreateKey(
            string text,
            string sourceLanguage,
            string targetLanguage)
        {
            return (
                text.Trim(),
                sourceLanguage.Trim().ToUpperInvariant(),
                targetLanguage.Trim().ToUpperInvariant()
            );
        }
    }
}
