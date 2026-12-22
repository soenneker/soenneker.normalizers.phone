using Soenneker.Normalizers.Phone.Abstract;
using Soenneker.Normalizers.Base;
using Microsoft.Extensions.Logging;
using System;
using System.Runtime.CompilerServices;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Soenneker.Normalizers.Phone;

/// <inheritdoc cref="IPhoneNormalizer" />
public sealed class PhoneNormalizer : BaseNormalizer<string?, string?>, IPhoneNormalizer
{
    public PhoneNormalizer(ILogger<PhoneNormalizer> logger) : base(logger)
    {
    }

    protected override string? NormalizeCore(string? input)
    {
        if (input is null || input.Length < 10)
            return null;

        if (input.Length is >= 12 and <= 16 && input[0] == '+' && input[1] != '0' &&
            input.AsSpan(1).IndexOfAnyExceptInRange('0', '9') < 0)
            return input;

        if (input.Length == 10)
            return input.AsSpan().ContainsAnyExceptInRange('0', '9') ? null : string.Concat("+1", input);

        if (input.Length == 11 && input[0] == '1' && !input.AsSpan(1).ContainsAnyExceptInRange('0', '9'))
            return string.Concat("+", input);

        if (input.Length is >= 13 and <= 18 && input[0] == '0' && char.IsAsciiDigit(input[2]))
        {
            int prefix = input[1] == '0' ? 2 : input[1] == '1' && input[2] == '1' ? 3 : 0;
            if (prefix != 0 && input.Length - prefix is >= 11 and <= 15 && input[prefix] != '0' &&
                !input.AsSpan(prefix).ContainsAnyExceptInRange('0', '9'))
                return Create("+", input.AsSpan(prefix));
        }

        // Leave room for +1 before the digits and up to 18 digits including 011.
        Span<char> buffer = stackalloc char[20];
        int end = 2;
        if (Vector256.IsHardwareAccelerated && input.Length >= 48)
        {
            end = CollectDigits(input, buffer);
        }
        else
        {
            foreach (char c in input)
            {
                if (IsAsciiDigit(c))
                {
                    if (end == buffer.Length)
                        return null;
                    buffer[end++] = c;
                }
            }
        }

        if (end < 12)
            return null;

        if (end == 12)
        {
            buffer[0] = '+';
            buffer[1] = '1';
            return new string(buffer[..12]);
        }

        if (end == 13 && buffer[2] == '1')
        {
            buffer[1] = '+';
            return new string(buffer[1..13]);
        }

        int start = 2;
        if (!input.AsSpan().TrimStart().StartsWith("+", StringComparison.Ordinal))
        {
            if (buffer[2] != '0')
                return null;
            if (buffer[3] == '0')
                start += 2;
            else if (buffer[3] == '1' && buffer[4] == '1')
                start += 3;
            else
                return null;
        }

        if (end - start is < 11 or > 15 || buffer[start] == '0')
            return null;

        buffer[start - 1] = '+';
        return new string(buffer[(start - 1)..end]);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static int CollectDigits(ReadOnlySpan<char> input, Span<char> buffer)
    {
        int end = 2;
        while (input.Length >= 32)
        {
            ref ushort first = ref MemoryMarshal.GetReference(MemoryMarshal.Cast<char, ushort>(input));
            // Saturation ensures a non-ASCII character can never narrow to a digit.
            Vector256<byte> block = Vector256.NarrowWithSaturation(Vector256.LoadUnsafe(ref first), Vector256.LoadUnsafe(ref first, 16));
            uint mask = Vector256.LessThan(block - Vector256.Create((byte)'0'), Vector256.Create((byte)10)).ExtractMostSignificantBits();
            if (BitOperations.PopCount(mask) > buffer.Length - end)
                return -1;

            while (mask != 0)
            {
                buffer[end++] = input[BitOperations.TrailingZeroCount(mask)];
                mask &= mask - 1;
            }
            input = input[32..];
        }

        foreach (char c in input)
        {
            if (!IsAsciiDigit(c))
                continue;
            if (end == buffer.Length)
                return -1;
            buffer[end++] = c;
        }
        return end;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsAsciiDigit(char c) => (uint)(c - '0') <= 9;

    private static string Create(string prefix, ReadOnlySpan<char> digits)
    {
        // One allocation: the final string.
        return string.Concat(prefix.AsSpan(), digits);
    }
}
