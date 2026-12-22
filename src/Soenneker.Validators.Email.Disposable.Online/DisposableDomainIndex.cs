using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;
using System.Runtime.CompilerServices;

namespace Soenneker.Validators.Email.Disposable.Online;

internal sealed class DisposableDomainIndex
{
    private readonly byte[]? _data;
    private readonly uint[]? _slots;
    private readonly HashSet<string>? _fallback;

    internal int Count { get; }

    private DisposableDomainIndex(byte[] data, uint[] slots, int count)
    {
        _data = data;
        _slots = slots;
        Count = count;
    }

    private DisposableDomainIndex(HashSet<string> fallback)
    {
        _fallback = fallback;
        Count = fallback.Count;
    }

    internal static DisposableDomainIndex Create(DisposableDomainBuffer buffer)
    {
        if (buffer.Count is >= 256 and <= (1 << 20) && buffer.EncodedSize < 1 << 24 &&
            TryBuild(buffer) is { } index)
            return index;

        return new DisposableDomainIndex(buffer.ToSet());
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static DisposableDomainIndex? TryBuild(DisposableDomainBuffer buffer)
    {
        var data = GC.AllocateUninitializedArray<byte>((int)buffer.EncodedSize);
        // Keep occupancy below 62%. Scale the hash into the exact table size without rounding up to a power of two.
        var slots = new uint[buffer.Count * 13 / 8];
        int offset = 0;
        int count = 0;

        for (var block = 0; block < buffer.BlockCount; block++)
        {
            foreach (string domain in buffer.GetBlock(block))
            {
                data[offset++] = (byte)domain.Length;
                if (Ascii.FromUtf16(domain, data.AsSpan(offset), out _) != OperationStatus.Done)
                    return null;

                uint hash = (uint)string.GetHashCode(domain, StringComparison.OrdinalIgnoreCase);
                int slot = (int)(((ulong)hash * (uint)slots.Length) >> 32);
                int probes = 0;
                while (slots[slot] != 0)
                {
                    if (Matches(data, slots[slot], hash, domain))
                        break;
                    if (++probes > 128)
                        return null;

                    if (++slot == slots.Length)
                        slot = 0;
                }

                if (slots[slot] == 0)
                {
                    // Low hash byte plus a nonzero 24-bit offset just past the length prefix.
                    slots[slot] = (hash << 24) | (uint)offset;
                    count++;
                }

                offset += domain.Length;
            }
        }

        return count < buffer.Count / 3 ? null : new DisposableDomainIndex(data, slots, count);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool Contains(ReadOnlySpan<char> domain)
    {
        if (_slots is null)
            return _fallback!.GetAlternateLookup<ReadOnlySpan<char>>().Contains(domain);

        uint hash = (uint)string.GetHashCode(domain, StringComparison.OrdinalIgnoreCase);
        int slot = (int)(((ulong)hash * (uint)_slots.Length) >> 32);
        uint entry;
        while ((entry = _slots[slot]) != 0)
        {
            if (Matches(_data!, entry, hash, domain))
                return true;

            if (++slot == _slots.Length)
                slot = 0;
        }

        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Matches(byte[] data, uint entry, uint hash, ReadOnlySpan<char> domain)
    {
        if ((entry >> 24) != (byte)hash)
            return false;

        int offset = (int)(entry & 0xFFFFFF);
        int length = data[offset - 1];
        return length == domain.Length && Ascii.EqualsIgnoreCase(data.AsSpan(offset, length), domain);
    }
}
