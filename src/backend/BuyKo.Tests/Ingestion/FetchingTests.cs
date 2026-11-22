using System.Net;
using BuyKo.Ingestion.Fetching;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace BuyKo.Tests.Ingestion;

public sealed class FetchingTests
{
    private static readonly Uri Url = new("https://shop.test/ua/cat/");

    [Fact]
    public async Task Throttle_SecondRequestToTheSameHostWaitsTheInterval()
    {
        var time = new FakeTimeProvider();
        var throttle = new RequestThrottle(time);

        await throttle.WaitTurnAsync("shop.test", TimeSpan.FromSeconds(1), CancellationToken.None);
        var second = throttle.WaitTurnAsync("shop.test", TimeSpan.FromSeconds(1), CancellationToken.None);
        var otherHost = throttle.WaitTurnAsync("other.test", TimeSpan.FromSeconds(1), CancellationToken.None);

        Assert.True(otherHost.IsCompleted);
        time.Advance(TimeSpan.FromMilliseconds(999));
        Assert.False(second.IsCompleted);

        time.Advance(TimeSpan.FromMilliseconds(1));
        await second.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Throttle_NeverGoesBelowOneSecond()
    {
        var time = new FakeTimeProvider();
        var throttle = new RequestThrottle(time);

        await throttle.WaitTurnAsync("shop.test", TimeSpan.FromMilliseconds(100), CancellationToken.None);
        var second = throttle.WaitTurnAsync("shop.test", TimeSpan.FromMilliseconds(100), CancellationToken.None);

        time.Advance(TimeSpan.FromMilliseconds(500));
        Assert.False(second.IsCompleted);
        time.Advance(TimeSpan.FromMilliseconds(500));
        await second.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Fetcher_RetriesTemporaryFailure()
    {
        var (fetcher, time, handler) = Create(HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);

        var page = await WithFakeTime(time, fetcher.GetAsync(Url, TimeSpan.FromSeconds(1), CancellationToken.None));

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal("<html>ok</html>", page.Html);
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task Fetcher_DoesNotRetryForbidden()
    {
        var (fetcher, time, handler) = Create(HttpStatusCode.Forbidden, HttpStatusCode.OK);

        var error = await Assert.ThrowsAsync<AccessDeniedException>(() =>
            WithFakeTime(time, fetcher.GetAsync(Url, TimeSpan.FromSeconds(1), CancellationToken.None)));
        Assert.Equal(1, handler.Calls);
        Assert.Equal((HttpStatusCode.Forbidden, false, Url), (error.StatusCode, error.IsBotChallenge, error.Url));
    }

    [Fact]
    public async Task Fetcher_RecognizesCloudflareBotChallenge()
    {
        // Seen on silpo.ua and e-zoo.ua: 403 with "cf-mitigated: challenge" and a "Just a moment..." page.
        var time = new FakeTimeProvider();
        var handler = new ScriptedHandler([HttpStatusCode.Forbidden], headers: ("cf-mitigated", "challenge"));
        var fetcher = new PageFetcher(new HttpClient(handler), new RequestThrottle(time), time, NullLogger<PageFetcher>.Instance);

        var error = await Assert.ThrowsAsync<AccessDeniedException>(() =>
            WithFakeTime(time, fetcher.GetAsync(Url, TimeSpan.FromSeconds(1), CancellationToken.None)));

        Assert.True(error.IsBotChallenge);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Fetcher_GivesUpAfterMaxAttempts()
    {
        var (fetcher, time, handler) = Create(HttpStatusCode.BadGateway, HttpStatusCode.BadGateway, HttpStatusCode.BadGateway, HttpStatusCode.OK);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            WithFakeTime(time, fetcher.GetAsync(Url, TimeSpan.FromSeconds(1), CancellationToken.None)));
        Assert.Equal(PageFetcher.MaxAttempts, handler.Calls);
    }

    [Fact]
    public async Task Fetcher_404IsAnAnswerNotAnError()
    {
        var (fetcher, time, _) = Create(HttpStatusCode.NotFound);

        var page = await WithFakeTime(time, fetcher.GetAsync(Url, TimeSpan.FromSeconds(1), CancellationToken.None));

        Assert.True(page.IsNotFound);
        Assert.Null(page.Html);
    }

    private static (PageFetcher Fetcher, FakeTimeProvider Time, ScriptedHandler Handler) Create(params HttpStatusCode[] answers)
    {
        var time = new FakeTimeProvider();
        var handler = new ScriptedHandler(answers);
        var fetcher = new PageFetcher(new HttpClient(handler), new RequestThrottle(time), time, NullLogger<PageFetcher>.Instance);
        return (fetcher, time, handler);
    }

    /// <summary>Moves fake time forward until the task finishes, so throttle and retry pauses pass instantly.</summary>
    private static async Task<T> WithFakeTime<T>(FakeTimeProvider time, Task<T> task)
    {
        for (var i = 0; i < 200 && !task.IsCompleted; i++)
        {
            await Task.Delay(5);
            time.Advance(TimeSpan.FromMilliseconds(500));
        }

        return await task;
    }

    private sealed class ScriptedHandler(HttpStatusCode[] answers, params (string Name, string Value)[] headers) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var status = answers[Math.Min(Calls++, answers.Length - 1)];
            var response = new HttpResponseMessage(status) { Content = new StringContent(status == HttpStatusCode.OK ? "<html>ok</html>" : "") };
            foreach (var (name, value) in headers)
            {
                response.Headers.TryAddWithoutValidation(name, value);
            }

            return Task.FromResult(response);
        }
    }
}
