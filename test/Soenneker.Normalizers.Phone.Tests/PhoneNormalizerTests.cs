using Soenneker.Normalizers.Phone.Abstract;
using Soenneker.Tests.HostedUnit;
using AwesomeAssertions;

namespace Soenneker.Normalizers.Phone.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class PhoneNormalizerTests : HostedUnitTest
{
    private readonly IPhoneNormalizer _util;

    public PhoneNormalizerTests(Host host) : base(host)
    {
        _util = Resolve<IPhoneNormalizer>(true);
    }

    [Test]
    public void Default()
    {

    }

    [Test]
    [Arguments("(412) 555-0100", "+14125550100")]
    [Arguments("1-412-555-0100", "+14125550100")]
    [Arguments(" +44 20 7946 0958", "+442079460958")]
    [Arguments("011 44 20 7946 0958", "+442079460958")]
    [Arguments("00442079460958", "+442079460958")]
    [Arguments("011442079460958", "+442079460958")]
    [Arguments("00 44 20 7946 0958", "+442079460958")]
    public void Normalizes_supported_dialing_forms(string input, string expected)
    {
        _util.Normalize(input).Should().Be(expected);
    }

    [Test]
    [Arguments("+00 44 20 7946 0958")]
    [Arguments("44 20 7946 0958")]
    [Arguments("12345")]
    [Arguments(null)]
    public void Rejects_unsupported_or_invalid_forms(string? input)
    {
        _util.Normalize(input).Should().BeNull();
    }

    [Test]
    public void Long_separator_runs_preserve_prefixes_and_digit_limits()
    {
        string gap = new string('-', 96);
        _util.Normalize(new string('\u0131', 96) + "4125550100").Should().Be("+14125550100");
        _util.Normalize(gap + "412" + gap + "5550100").Should().Be("+14125550100");
        _util.Normalize("011" + gap + "123456789012345" + gap).Should().Be("+123456789012345");
        _util.Normalize("011" + gap + "1234567890123456").Should().BeNull();
        _util.Normalize("+" + gap + "00442079460958").Should().BeNull();
    }
}
