using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;

namespace Soenneker.Validators.Email.Disposable.Online;

// A streaming JSON collection. Fixed-size blocks avoid reallocating and copying the whole
// reference array as the feed grows. The final count sizes the lookup table once.
internal sealed class DisposableDomainBuffer : ICollection<string>, IDisposable
{
    private readonly List<string[]> _blocks = [];
    private string[] _current = Array.Empty<string>();
    private int _used;

    internal int BlockCount => _blocks.Count;

    internal ReadOnlySpan<string> GetBlock(int index)
    {
        string[] block = _blocks[index];
        return block == _current ? block.AsSpan(0, _used) : block;
    }

    internal long EncodedSize { get; private set; }

    public int Count { get; private set; }
    public bool IsReadOnly => false;

    public void Add(string item)
    {
        if (_used == _current.Length)
        {
            _current = _current.Length < 2048
                ? new string[Math.Max(4, _current.Length * 2)]
                : ArrayPool<string>.Shared.Rent(4096);
            _blocks.Add(_current);
            _used = 0;
        }

        // Each short ASCII domain needs a length byte. Other feeds use the normal string set.
        EncodedSize += item is { Length: <= byte.MaxValue } ? item.Length + 1 : int.MaxValue;
        _current[_used++] = item;
        Count++;
    }

    public void Dispose()
    {
        foreach (string[] block in _blocks)
        {
            if (block.Length >= 4096)
                ArrayPool<string>.Shared.Return(block, clearArray: true);
        }

        _blocks.Clear();
        _current = Array.Empty<string>();
        _used = 0;
        Count = 0;
        EncodedSize = 0;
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
