using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using XIVShinies.SyncPlugin;
using XIVShinies.SyncPlugin.Api;
using XIVShinies.SyncPlugin.Windows;

namespace XIVShinies.SyncPlugin.Tests.Windows;

// Each answer handed out is drawn under the token box, so it must be about the token in the box.
public sealed class TokenVerifierTests : IDisposable
{
    private readonly HeldHandler handler = new();
    private readonly ApiClient client;
    private readonly TokenVerifier verifier;

    public TokenVerifierTests()
    {
        var settings = new PluginSettings { Token = "xvs_0123456789012345678901234567890123456789abc" };
        client = new ApiClient(settings, "1.2.3", handler);
        verifier = new TokenVerifier(client);
    }

    public void Dispose()
    {
        verifier.Dispose();
        client.Dispose();
    }

    // Holds requests until Release is called, then answers those and every later one with a 401.
    private sealed class HeldHandler : HttpMessageHandler
    {
        private readonly TaskCompletionSource released =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Release() => released.TrySetResult();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await released.Task.WaitAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        }
    }

    private void FinishCheck()
    {
        handler.Release();
        Assert.True(SpinWait.SpinUntil(() => !verifier.InFlight, TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void An_answer_is_handed_out_once()
    {
        verifier.Start();
        FinishCheck();

        Assert.Equal(ApiStatus.InvalidToken, verifier.TakeResult()?.Status);
        Assert.Null(verifier.TakeResult());
    }

    [Fact]
    public void An_answer_that_arrives_after_an_edit_is_dropped()
    {
        verifier.Start();
        verifier.Forget();
        FinishCheck();

        Assert.Null(verifier.TakeResult());
    }

    [Fact]
    public void An_answer_already_waiting_when_the_token_is_edited_is_dropped()
    {
        verifier.Start();
        FinishCheck();
        verifier.Forget();

        Assert.Null(verifier.TakeResult());
    }

    [Fact]
    public void A_check_started_after_a_dropped_one_hands_out_its_answer()
    {
        verifier.Start();
        verifier.Forget();
        FinishCheck();

        verifier.Start();
        FinishCheck();

        Assert.Equal(ApiStatus.InvalidToken, verifier.TakeResult()?.Status);
    }
}
