using System;
using System.Collections;
using System.Collections.Generic;

namespace Soenneker.Validators.Email.Disposable.Online;

// A streaming JSON collection. Fixed-size blocks avoid reallocating and copying the whole
// reference array as the feed grows. The final count sizes the case-insensitive set once.
internal sealed class DisposableDomainBuffer : ICollection<string>
{
    private readonly List<string[]> _blocks = [];
    private string[] _current = Array.Empty<string>();
    private int _used;

    public int Count { get; private set; }
    public bool IsReadOnly => false;

    public void Add(string item)
    {
        if (_used == _current.Length)
        {
            _current = new string[Math.Min(4096, Math.Max(4, _current.Length * 2))];
            _blocks.Add(_current);
            _used = 0;
        }

        _current[_used++] = item;
        Count++;
    }

    internal HashSet<string> ToSet()
    {
        var result = new HashSet<string>(Count, StringComparer.OrdinalIgnoreCase);
        foreach (string[] block in _blocks)
        {
            int length = block == _current ? _used : block.Length;
            for (int i = 0; i < length; i++)
                result.Add(block[i]);
        }

        if (result.Count < Count / 3)
            result.TrimExcess();

        return result;
    }

    public IEnumerator<string> GetEnumerator()
    {
        foreach (string[] block in _blocks)
        {
            int length = block == _current ? _used : block.Length;
            for (int i = 0; i < length; i++)
                yield return block[i];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    // This internal adapter only supports appending and enumeration.
    void ICollection<string>.Clear() => throw new NotSupportedException();
    void ICollection<string>.CopyTo(string[] array, int arrayIndex) => throw new NotSupportedException();
    bool ICollection<string>.Contains(string item) => throw new NotSupportedException();
    bool ICollection<string>.Remove(string item) => throw new NotSupportedException();
}
