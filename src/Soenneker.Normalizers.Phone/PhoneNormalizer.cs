using Soenneker.Normalizers.Phone.Abstract;
using Soenneker.Normalizers.Base;
using Microsoft.Extensions.Logging;
using System;
using System.Runtime.CompilerServices;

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

        Span<char> digits = stackalloc char[20]; // enough for 011/00 handling + headroom
        var count = 0;

        foreach (char c in input)
        {
            if (IsAsciiDigit(c))
            {
                if ((uint)count >= (uint)digits.Length)
                    return null;

                digits[count++] = c;
            }
        }

        if (count == 10)
            return Create("+1", digits[..10]);

        if (count == 11 && digits[0] == '1')
            return Create("+", digits[..11]);

        if (input.AsSpan().TrimStart().StartsWith("+", StringComparison.Ordinal))
        {
            if ((uint)count is >= 11 and <= 15 && digits[0] != '0')
                return Create("+", digits[..count]);

            return null;
        }

        if (count > 11)
        {
            // 011XXXXXXXX...
            if (count >= 3 && digits[0] == '0' && digits[1] == '1' && digits[2] == '1')
            {
                int len = count - 3;
                if ((uint)len is >= 11 and <= 15 && digits[3] != '0')
                    return Create("+", digits.Slice(3, len));
                return null;
            }

            // 00XXXXXXXX...
            if (count >= 2 && digits[0] == '0' && digits[1] == '0')
            {
                int len = count - 2;
                if ((uint)len is >= 11 and <= 15 && digits[2] != '0')
                    return Create("+", digits.Slice(2, len));
                return null;
            }
        }

        return null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsAsciiDigit(char c) => (uint)(c - '0') <= 9;

    private static string Create(string prefix, ReadOnlySpan<char> digits)
    {
        // One allocation: the final string.
        return string.Concat(prefix.AsSpan(), digits);
    }
}
