using GKU.DigitaleLiturgie.LiturgieOnderdeelInterpretation;
using GKU.DigitaleLiturgie.Models;
using GKU.PortaalApi;
using GKU.DigitaleLiturgie.WebApp.Models;
using GKU.DigitaleLiturgie.WebApp.Pages;
using GKU.DigitaleLiturgie.WebApp.Services;
using GKU.PortaalApi.Dto;
using GKU.PortaalApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using BibleRepository = GKU.DigitaleLiturgie.BijbelRepository.BijbelRepository;
using HymnRepository = GKU.DigitaleLiturgie.LiedbundelsRepository.LiedbundelsRepository;

namespace GKU.DigitaleLiturgie.Tests;

public sealed class CoreBehaviorTests
{
    [Fact]
    public async Task ZoekModel_DefaultsToTheCurrentDateInTheChurchTimeZone()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Amsterdam");
        var before = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);
        var model = new ZoekModel(null!, NullLogger<ZoekModel>.Instance)
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext() }
        };

        await model.OnGetAsync(null, null, null);

        var after = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);
        Assert.Contains((model.Jaar, model.Maand), new[] { (before.Year, before.Month), (after.Year, after.Month) });
    }

    [Fact]
    public void BrailleHtmlBuilder_FlattensVerseLineBreaksAndKeepsSemanticHeadings()
    {
        var dienst = new DienstModel();
        dienst.Liederen.Add(new LiturgieOnderdeelModel
        {
            Koptekst = "Lied <1>",
            Tekstregels = ["1 Eerste regel\r\n tweede regel\rderde regel\n"]
        });
        for (var nummer = 2; nummer <= 5; nummer++)
        {
            dienst.Liederen.Add(new LiturgieOnderdeelModel { Koptekst = $"Lied {nummer}", Tekstregels = [] });
        }
        dienst.Lezingen.Add(new LiturgieOnderdeelModel
        {
            Koptekst = "Johannes 3:16",
            Tekstregels = ["16. Want alzo lief\nheeft God de wereld"]
        });

        var html = BrailleHtmlBuilder.Build(dienst, "De Poort", "zondag 1 januari 2026 om 10:00");

        Assert.Contains("<html lang=\"nl\">", html);
        Assert.Contains("<h1>Liturgie voor brailleleesregel</h1>", html);
        Assert.Contains("<h3>Lied &lt;1&gt;</h3>", html);
        Assert.Contains("<p>1 Eerste regel tweede regel derde regel</p>", html);
        Assert.Contains("<p>16. Want alzo lief heeft God de wereld</p>", html);
        Assert.True(html.IndexOf("<h3>Lied 4</h3>", StringComparison.Ordinal) < html.IndexOf("<h3>Schriftlezingen en tekstgedeelten</h3>", StringComparison.Ordinal));
        Assert.True(html.IndexOf("<h3>Schriftlezingen en tekstgedeelten</h3>", StringComparison.Ordinal) < html.IndexOf("<h3>Lied 5</h3>", StringComparison.Ordinal));
    }

    [Fact]
    public void BrailleHtmlBuilder_CreatesChurchDateAndTimeFilename()
    {
        Assert.Equal("poort-20261122-1700.html", BrailleHtmlBuilder.CreateFileName(
            "De Poort", new DateTimeOffset(2026, 11, 22, 17, 0, 0, TimeSpan.FromHours(1))));
    }

    [Fact]
    public void BrailleHtmlBuilder_UsesFallbackWhenServiceTimeIsUnknown()
    {
        Assert.Equal("kerk-datum-onbekend-tijd-onbekend.html", BrailleHtmlBuilder.CreateFileName("", null));
    }

    [Fact]
    public void CouplettenVerwijzing_EqualityIncludesStartAndEnd()
    {
        var first = new CouplettenVerwijzing { CoupletVanaf = 2, CoupletTotEnMet = 4 };
        var equal = new CouplettenVerwijzing { CoupletVanaf = 2, CoupletTotEnMet = 4 };
        var differentStart = new CouplettenVerwijzing { CoupletVanaf = 3, CoupletTotEnMet = 4 };

        Assert.Equal(first, equal);
        Assert.Equal(first.GetHashCode(), equal.GetHashCode());
        Assert.NotEqual(first, differentStart);
    }

    [Fact]
    public void Lied_EqualVerseRangesHaveEqualHashCodes()
    {
        var first = CreateLied(2);
        var equal = CreateLied(2);
        var different = CreateLied(3);

        Assert.Equal(first, equal);
        Assert.Equal(first.GetHashCode(), equal.GetHashCode());
        Assert.NotEqual(first, different);
    }

    [Fact]
    public void LiedInterpreter_ParsesListsAndRangesAndRejectsMalformedInput()
    {
        var interpreter = new LiedInterpreter(NullLogger<LiedInterpreter>.Instance);

        var lied = interpreter.Interpret((int)LiedType.Gezang, 107, "2, 4 t/m 5 & 7");

        Assert.NotNull(lied);
        Assert.Equal(["2", "4-5", "7"], lied.Coupletten.Select(couplet => couplet.ToString()));
        Assert.Null(interpreter.Interpret((int)LiedType.Gezang, 107, "2-x"));
    }

    [Fact]
    public void SchriftlezingInterpreter_ParsesSimpleVerseRange()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var repository = new BibleRepository(cache);
        var interpreter = new SchriftlezingInterpreter(NullLogger<SchriftlezingInterpreter>.Instance, repository);

        var reading = Assert.Single(interpreter.Interpret("Johannes 3:16-18"));

        Assert.Equal("Johannes", reading.Bijbelboek);
        Assert.Equal("3:16-18", Assert.Single(reading.Verwijzingen).ToString());
    }

    [Theory]
    [InlineData("Johannes 3:16-4:2", "Johannes 3:16-4:2")]
    [InlineData("Psalmen 23:1, 3", "Psalmen 23:1, 23:3")]
    [InlineData("Prediker 3: 10-14 en 18-22", "Prediker 3:10-14, 3:18-22")]
    public void ScriptureInterpreter_PreservesRangesAndCommaSeparatedVerses(string input, string expected)
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var interpreter = new SchriftlezingInterpreter(NullLogger<SchriftlezingInterpreter>.Instance, new BibleRepository(cache));

        Assert.Equal(expected, Assert.Single(interpreter.Interpret(input)).ToString());
    }

    [Theory]
    [InlineData("1 Cor 13:1", "1 Korintiërs", "13:1")]
    [InlineData("1 Corinthians 13:1", "1 Korintiërs", "13:1")]
    [InlineData("2 Cor 5:17", "2 Korintiërs", "5:17")]
    [InlineData("Richteren 1:1", "Rechters", "1:1")]
    [InlineData("1. Johannes 3:16", "1 Johannes", "3:16")]
    [InlineData("1. Korintiërs 13:1", "1 Korintiërs", "13:1")]
    [InlineData("HC zondag 1", "Heidelbergse Catechismus", "1")]
    public void ScriptureInterpreter_NormalizesSupportedAliases(string input, string expectedBook, string expectedReference)
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var interpreter = new SchriftlezingInterpreter(NullLogger<SchriftlezingInterpreter>.Instance, new BibleRepository(cache));

        var reading = Assert.Single(interpreter.Interpret(input));

        Assert.Equal(expectedBook, reading.Bijbelboek);
        Assert.Equal(expectedReference, Assert.Single(reading.Verwijzingen).ToString());
    }

    [Fact]
    public void SchriftlezingInterpreter_RejectsNumbersThatOverflowInsteadOfParsingLaterDigits()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var interpreter = new SchriftlezingInterpreter(NullLogger<SchriftlezingInterpreter>.Instance, new BibleRepository(cache));

        Assert.Throws<FormatException>(() => interpreter.Interpret("Johannes 999999999999999999999:1").ToArray());
    }

    [Fact]
    public async Task DienstModelFactory_KeepsScriptureReadingAndTextSeparate()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var factory = CreateDienstModelFactory(cache);
        var service = CreateService(scriptureReading: "Johannes 3:16", scriptureText: "Johannes 3:17");

        var result = await factory.CreateAsync(service);

        Assert.Single(result.Lezingen);
        Assert.Single(result.Teksten);
        Assert.Contains("3:16.", result.Lezingen.Single().Tekstregels[0]);
        Assert.Contains("3:17.", result.Teksten.Single().Tekstregels[0]);
    }

    [Fact]
    public async Task DienstModelFactory_IncludesAllScriptureRangesAndRepeatsChapterOnlyWhenItChanges()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var factory = CreateDienstModelFactory(cache);
        var service = CreateService(
            scriptureReading: "Prediker 3: 10-14 en 18-22 en 4:1-2 en Johannes 1:1-2",
            scriptureText: "Prediker 3:11");

        var result = await factory.CreateAsync(service);

        var gelezenVerzen = result.Lezingen.First().Tekstregels;
        Assert.Equal(
            ["3:10.", "11.", "12.", "13.", "14.", "18.", "19.", "20.", "21.", "22.", "4:1.", "2."],
            gelezenVerzen.Select(regel => regel[..(regel.IndexOf(". ", StringComparison.Ordinal) + 1)]));
        Assert.StartsWith("1:1.", result.Lezingen.Last().Tekstregels[0]);
        Assert.StartsWith("3:11.", Assert.Single(Assert.Single(result.Teksten).Tekstregels));
    }

    [Fact]
    public async Task DienstModelFactory_ReportsUnknownScriptureAndSongInsteadOfDroppingThem()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var factory = CreateDienstModelFactory(cache);
        var service = CreateService(scriptureReading: "Onbekend 1:1") with
        {
            Songs = [new SongDto(999, 1, null, null)]
        };

        var result = await factory.CreateAsync(service);

        Assert.Contains("De volledige Bijbeltekst kon niet worden weergegeven", Assert.Single(result.Lezingen).Tekstregels[0]);
        Assert.Contains("De liedtekst kon niet worden weergegeven", Assert.Single(result.Liederen).Tekstregels[0]);
    }

    [Fact]
    public async Task LiedtekstModelFactory_PreservesStoredLineBreaksAndSelectsRequestedVerse()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var repository = new HymnRepository(NullLogger<HymnRepository>.Instance, cache);
        var factory = new LiedtekstModelFactory(repository);
        var lied = new Lied { Type = LiedType.Gezang, Nummer = 107 };
        lied.Coupletten.Add(new CouplettenVerwijzing { CoupletVanaf = 2 });

        var result = await factory.CreateAsync(lied);

        var vers = Assert.Single(result.Tekstregels);
        Assert.StartsWith("2 ", vers);
        Assert.Contains('\n', vers);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(7, 2)]
    public async Task DienstService_UsesUrkLocalOffsetForHistoricalServiceTime(int month, int expectedOffsetHours)
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var serviceDto = CreateService(time: new TimeDto(10, 0, null));
        var date = new DateTimeOffset(2026, month, 4, 0, 0, 0, TimeSpan.Zero);
        var apiClient = new FakePortaalApiClient([new DateDto(date, [serviceDto])]);
        var service = new DienstService(NullLogger<DienstService>.Instance, apiClient, CreateDienstModelFactory(cache));

        var results = await service.FindAsync(Kerk.Poort, 2026, month);

        var tijdstip = Assert.Single(results).Tijdstip;
        Assert.NotNull(tijdstip);
        Assert.Equal(10, tijdstip.Value.Hour);
        Assert.Equal(TimeSpan.FromHours(expectedOffsetHours), tijdstip.Value.Offset);
    }

    [Fact]
    public async Task DienstService_FindsServicesInChronologicalOrder()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var days = new[]
        {
            new DateDto(new DateTimeOffset(2026, 2, 2, 0, 0, 0, TimeSpan.Zero),
                [CreateService(id: 3, time: new TimeDto(10, 0, null)), CreateService(id: 2, time: new TimeDto(9, 0, null))]),
            new DateDto(new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero),
                [CreateService(id: 1, time: new TimeDto(11, 0, null))])
        };
        var service = new DienstService(NullLogger<DienstService>.Instance,
            new FakePortaalApiClient(days), CreateDienstModelFactory(cache));

        var results = await service.FindAsync(Kerk.Poort, 2026, 2);

        Assert.Equal([1, 2, 3], results.Select(dienst => dienst.Id));
    }

    [Fact]
    public async Task DienstService_UsesDayAndTimeWhenHistoricalServiceHasNoDateTime()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var date = new DateTimeOffset(2026, 1, 4, 0, 0, 0, TimeSpan.Zero);
        var serviceDto = CreateService(time: new TimeDto(10, 0, null), id: 123) with
        {
            Day = new DayDto(date, null, null, null, null)
        };
        var service = new DienstService(NullLogger<DienstService>.Instance,
            new FakePortaalApiClient([], serviceDto), CreateDienstModelFactory(cache));

        var result = await service.CreateAsync(123);

        Assert.Equal(new DateTimeOffset(2026, 1, 4, 10, 0, 0, TimeSpan.FromHours(1)), result.Tijdstip);
    }

    [Fact]
    public async Task DienstService_IncludesOnlyAnnouncementsForTheServiceDay()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var serviceDto = CreateService() with { DayId = 1398 };
        var apiClient = new FakePortaalApiClient([], serviceDto,
        [
            new AnnouncementDto(-1, "Vandaag", "Tekst", 1398),
            new AnnouncementDto(-2, "Andere dag", "Tekst", 1397)
        ]);
        var service = new DienstService(NullLogger<DienstService>.Instance, apiClient, CreateDienstModelFactory(cache));

        var result = await service.CreateAsync(Kerk.Poort);

        Assert.Equal(1398, result.DayId);
        Assert.Equal("Vandaag", Assert.Single(result.Afkondigingen).Title);
        Assert.Equal(Kerk.Poort, apiClient.LastAnnouncementChurch);
    }

    [Fact]
    public async Task DienstService_DoesNotRequestAnnouncementsForHistoricalServices()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var apiClient = new FakePortaalApiClient([], CreateService(id: 123) with { DayId = 1398 },
            [new AnnouncementDto(-1, "Actueel", "Tekst", 1398)]);
        var service = new DienstService(NullLogger<DienstService>.Instance, apiClient, CreateDienstModelFactory(cache));

        var result = await service.CreateAsync(123);

        Assert.Empty(result.Afkondigingen);
        Assert.Null(apiClient.LastAnnouncementChurch);
    }

    [Fact]
    public async Task DienstService_KeepsServiceAvailableWhenAnnouncementsFail()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var apiClient = new FakePortaalApiClient([], CreateService() with { DayId = 1398 }, announcementsUnavailable: true);
        var service = new DienstService(NullLogger<DienstService>.Instance, apiClient, CreateDienstModelFactory(cache));

        var result = await service.CreateAsync(Kerk.Poort);

        Assert.True(result.AfkondigingenNietBeschikbaar);
        Assert.Equal(1, result.Id);
    }

    [Fact]
    public async Task DienstService_ForwardsCancellationTokenToPortalClient()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var apiClient = new FakePortaalApiClient([]);
        var service = new DienstService(NullLogger<DienstService>.Instance, apiClient, CreateDienstModelFactory(cache));
        using var cancellation = new CancellationTokenSource();

        await service.CreateAsync(Kerk.Poort, cancellation.Token);

        Assert.Equal(cancellation.Token, apiClient.LastCancellationToken);
    }

    private static Lied CreateLied(int couplet)
    {
        var result = new Lied { Type = LiedType.Gezang, Nummer = 107 };
        result.Coupletten.Add(new CouplettenVerwijzing { CoupletVanaf = couplet });
        return result;
    }

    private static DienstModelFactory CreateDienstModelFactory(IMemoryCache cache)
    {
        var bibleRepository = new BibleRepository(cache);
        var hymnRepository = new HymnRepository(NullLogger<HymnRepository>.Instance, cache);
        var scriptureInterpreter = new SchriftlezingInterpreter(NullLogger<SchriftlezingInterpreter>.Instance, bibleRepository);
        var songInterpreter = new LiedInterpreter(NullLogger<LiedInterpreter>.Instance);
        return new DienstModelFactory(
            NullLogger<DienstModelFactory>.Instance,
            scriptureInterpreter,
            songInterpreter,
            new BijbeltekstModelFactory(bibleRepository),
            new LiedtekstModelFactory(hymnRepository));
    }

    private static ServiceDto CreateService(
        string? scriptureReading = null,
        string? scriptureText = null,
        TimeDto? time = null,
        int id = 1) => new(
            Id: id,
            Day: null,
            DateTime: null,
            Time: time,
            ChurchId: (int)Kerk.Poort,
            Church: null,
            Preacher: null,
            Organist: null,
            Description: null,
            ScriptureReading: scriptureReading,
            ScriptureText: scriptureText,
            Theme: null,
            Notes: null,
            DownloadAvailable: null,
            DownloadPath: null,
            StreamPath: null,
            YoutubeId: null,
            YoutubeUrl: null,
            Songs: null);

    private sealed class FakePortaalApiClient(
        DateDto[] days,
        ServiceDto? serviceDto = null,
        AnnouncementDto[]? announcements = null,
        bool announcementsUnavailable = false) : IPortaalApiClient
    {
        public CancellationToken LastCancellationToken { get; private set; }
        public Kerk? LastAnnouncementChurch { get; private set; }

        public Task<ServiceDto> GetAsync(Kerk kerk, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            return Task.FromResult(serviceDto ?? CreateService());
        }

        public Task<ServiceDto> GetServiceByIdAsync(int serviceId, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            return Task.FromResult(serviceDto ?? CreateService(id: serviceId));
        }

        public Task<AnnouncementDto[]> GetAnnouncementsTodayAsync(Kerk kerk, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            LastAnnouncementChurch = kerk;
            if (announcementsUnavailable) throw new HttpRequestException();
            return Task.FromResult(announcements ?? []);
        }

        public Task<DateDto[]> GetDaysAsync(Kerk kerk, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            return Task.FromResult(days);
        }
    }
}
