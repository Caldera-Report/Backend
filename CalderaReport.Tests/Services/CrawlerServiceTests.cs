using CalderaReport.Services;
using CalderaReport.Domain.DestinyApi;
using FluentAssertions;
using System.Collections.Concurrent;
using System.Reflection;

namespace CalderaReport.Tests.Services;

public class CrawlerServiceTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData(0.0, null)]
    [InlineData(-1.0, null)]
    [InlineData(1.5, null)]
    [InlineData(double.NaN, null)]
    [InlineData(double.PositiveInfinity, null)]
    [InlineData(2147483648.0, null)]
    [InlineData(1.0, 1)]
    [InlineData(2.0, 2)]
    [InlineData(3.0, 3)]
    public void GetPlayerCount_OnlyAcceptsPositiveWholeCounts(double? value, int? expected)
    {
        var method = typeof(CrawlerService).GetMethod("GetPlayerCount",
            BindingFlags.NonPublic | BindingFlags.Static, new[] { typeof(double?) });

        method!.Invoke(null, new object?[] { value }).Should().Be(expected);
    }

    [Fact]
    public void GetPlayerCount_IncludesPrivatePlayersAndDeduplicatesCharacterSwitches()
    {
        var report = new PostGameCarnageReportData
        {
            entries = new[]
            {
                Participant("123", true), Participant("123", true), Participant("456", false)
            }
        };

        CountParticipants(report).Should().Be(2);
        CountParticipants(new PostGameCarnageReportData { entries = Array.Empty<Entry>() }).Should().BeNull();
        CountParticipants(new PostGameCarnageReportData
        {
            entries = new[] { Participant("123", true), Participant("", false) }
        }).Should().BeNull();
    }

    private static Entry Participant(string membershipId, bool isPublic) => new()
    {
        player = new PGCRPlayer
        {
            destinyUserInfo = new Destinyuserinfo { membershipId = membershipId, isPublic = isPublic }
        }
    };

    private static int? CountParticipants(PostGameCarnageReportData report)
    {
        var method = typeof(CrawlerService).GetMethod("GetPlayerCount",
            BindingFlags.NonPublic | BindingFlags.Static, new[] { typeof(PostGameCarnageReportData) });
        return (int?)method!.Invoke(null, new object[] { report });
    }

    [Fact]
    public void GetNextSessionId_WhenCalledMultipleTimes_IncrementsPerKey()
    {
        var counters = new ConcurrentDictionary<(long ReportId, long PlayerId), int>();
        var method = typeof(CrawlerService)
            .GetMethod("GetNextSessionId", BindingFlags.NonPublic | BindingFlags.Static);

        method.Should().NotBeNull();
        var first = (int)method!.Invoke(null, new object[] { counters, 100L, 42L })!;
        var second = (int)method.Invoke(null, new object[] { counters, 100L, 42L })!;
        var otherKey = (int)method.Invoke(null, new object[] { counters, 101L, 42L })!;

        first.Should().Be(1);
        second.Should().Be(2);
        otherKey.Should().Be(1);
    }

    [Fact]
    public void TryResolveCanonicalActivityName_UsesExactOrSuffixMatchesWithoutSubstringBleed()
    {
        var canonicalNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Conquest: //node.ovrd.AVALON//"] = "Conquest: //node.ovrd.AVALON//",
            ["Ultimate Conquest: //node.ovrd.AVALON//"] = "Ultimate Conquest: //node.ovrd.AVALON//",
            ["The Warrior"] = "The Warrior"
        };

        var method = typeof(CrawlerService)
            .GetMethod("TryResolveCanonicalActivityName", BindingFlags.NonPublic | BindingFlags.Static);

        method.Should().NotBeNull();

        var conquest = (string?)method!.Invoke(null, new object[] { "Conquest: //node.ovrd.AVALON//", canonicalNames });
        var ultimate = (string?)method.Invoke(null, new object[] { "Ultimate Conquest: //node.ovrd.AVALON//", canonicalNames });
        var empireHunt = (string?)method.Invoke(null, new object[] { "Empire Hunt: The Warrior", canonicalNames });

        conquest.Should().Be("Conquest: //node.ovrd.AVALON//");
        ultimate.Should().Be("Ultimate Conquest: //node.ovrd.AVALON//");
        empireHunt.Should().Be("The Warrior");
    }

    [Fact]
    public void NormalizeActivityName_CollapsesWhitespaceAndStripsCustomizeSuffix()
    {
        var method = typeof(CrawlerService)
            .GetMethod("NormalizeActivityName", BindingFlags.NonPublic | BindingFlags.Static);

        method.Should().NotBeNull();

        var raw = "Empire Hunt:\u00A0  The Dark Priestess: Customize";
        var normalized = (string?)method!.Invoke(null, new object[] { raw });

        normalized.Should().Be("Empire Hunt: The Dark Priestess");
    }
}
