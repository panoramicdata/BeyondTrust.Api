using Microsoft.Extensions.Logging;
using System.Net;
using BeyondTrust.Api.Handlers;

namespace BeyondTrust.Api.Test.Core;

public partial class RetryHandlerTests
{
	/// <summary>A transport that never answers: it waits until its cancellation token fires.</summary>
	private static DelegateHandler Hanging()
		=> new(async (_, token) =>
		{
			await Task.Delay(Timeout.InfiniteTimeSpan, token);
			throw new InvalidOperationException("unreachable");
		});

	[Fact]
	public async Task AttemptTimeout_RaisesTimeoutException()
	{
		using var harness = new Harness(o => o.Timeout = TimeSpan.FromMilliseconds(1), Hanging());

		var act = () => harness.SendAsync(HttpMethod.Get);

		var thrown = await act.Should().ThrowAsync<TimeoutException>();
		thrown.Which.Message.Should().Be("BeyondTrust did not respond within 00:00:00.0010000.");
		thrown.Which.InnerException.Should().BeAssignableTo<OperationCanceledException>();
	}

	[Fact]
	public async Task CallerCancellation_RaisesOperationCanceled()
	{
		using var cts = new CancellationTokenSource();
		using var invoker = new HttpMessageInvoker(new RetryHandler(new EntitleClientOptions()) { InnerHandler = Hanging() });

		var sending = invoker.SendAsync(new HttpRequestMessage(HttpMethod.Get, Url), cts.Token);
		await cts.CancelAsync();
		var act = () => sending;

		await act.Should().ThrowAsync<OperationCanceledException>();
	}

	[Fact]
	public async Task CallerCancellation_DuringBackOff_RaisesOperationCanceled()
	{
		using var cts = new CancellationTokenSource();
		var stub = new StubHandler();
		stub.Enqueue(HttpStatusCode.ServiceUnavailable);
		var handler = new RetryHandler(new EntitleClientOptions { MaxRetries = 1 })
		{
			InnerHandler = stub,
			Delay = (_, token) =>
			{
				cts.Cancel();
				return Task.Delay(Timeout.InfiniteTimeSpan, token);
			}
		};
		using var invoker = new HttpMessageInvoker(handler);

		var act = () => invoker.SendAsync(new HttpRequestMessage(HttpMethod.Get, Url), cts.Token);

		await act.Should().ThrowAsync<OperationCanceledException>();
		stub.Calls.Should().ContainSingle();
	}

	[Fact]
	public async Task Client_DefaultDelay_RetriesWithoutWaitingForAZeroBackOff()
	{
		var stub = new StubHandler();
		stub.Enqueue(HttpStatusCode.ServiceUnavailable);
		stub.Enqueue(HttpStatusCode.OK, """{"count":5}""");
		using var client = TestClient.Create<EntitleClient>(stub, o => (o.MaxRetries, o.RetryBaseDelay) = (1, TimeSpan.Zero));

		var read = await client.For<IProbe>().GetAsync("5", TestContext.Current.CancellationToken);

		read.Count.Should().Be(5);
		stub.Calls.Should().HaveCount(2);
	}

	[Fact]
	public async Task Logging_NamesMethodPathAndAttempt_ButNeverTheQuery()
	{
		using var harness = new Harness().Respond(HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);

		using var response = await harness.SendAsync(HttpMethod.Get);

		harness.Logger.Entries.Should().Equal(
			(LogLevel.Debug, "BeyondTrust GET https://beyondtrust.test/api/1.0/assets/ (attempt 1)"),
			(LogLevel.Warning, "BeyondTrust returned 503 for GET https://beyondtrust.test/api/1.0/assets/; retrying in 00:00:01"),
			(LogLevel.Debug, "BeyondTrust GET https://beyondtrust.test/api/1.0/assets/ (attempt 2)"));
		harness.Logger.Messages.Should().NotContain(m => m.Contains("secret") || m.Contains('?'));
	}

	[Fact]
	public async Task WithoutALogger_StillRetries()
	{
		using var harness = new Harness(o => o.Logger = null).Respond(HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);

		using var response = await harness.SendAsync(HttpMethod.Get);

		response.StatusCode.Should().Be(HttpStatusCode.OK);
		harness.Logger.Entries.Should().BeEmpty();
	}

	[Fact]
	public async Task CancellationNotCausedByAnyToken_IsNotATimeout()
	{
		using var harness = new Harness(inner: new DelegateHandler((_, _) => throw new OperationCanceledException("inner")));

		var act = () => harness.SendAsync(HttpMethod.Get);

		(await act.Should().ThrowExactlyAsync<OperationCanceledException>()).Which.Message.Should().Be("inner");
	}

	[Fact]
	public async Task Client_Timeout_RaisesTimeoutException()
	{
		using var client = TestClient.Create<EntitleClient>(Hanging(), o => o.Timeout = TimeSpan.FromMilliseconds(1));

		var act = () => client.For<IProbe>().GetAsync("x", TestContext.Current.CancellationToken);

		await act.Should().ThrowAsync<TimeoutException>();
	}

	[Fact]
	public async Task Client_CallerCancellation_RaisesOperationCanceled()
	{
		using var cts = new CancellationTokenSource();
		using var client = TestClient.Create<EntitleClient>(Hanging());

		var sending = client.For<IProbe>().GetAsync("x", cts.Token);
		await cts.CancelAsync();
		var act = () => sending;

		await act.Should().ThrowAsync<OperationCanceledException>();
	}
}
