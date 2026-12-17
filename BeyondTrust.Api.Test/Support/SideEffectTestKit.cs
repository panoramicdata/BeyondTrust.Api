namespace BeyondTrust.Api.Test.Support;

/// <summary>
/// Assertions for the read-only mode, shared by every group (imported with <c>using static</c> by the test project): a
/// read-only client must refuse each operation that changes BeyondTrust before anything is sent, and still send reads,
/// including the read-only POSTs on its allow-list.
/// </summary>
internal static class SideEffectTestKit
{
	/// <summary>
	/// Asserts that a read-only client refuses <paramref name="call"/> with <paramref name="method"/> on
	/// <paramref name="path"/> (relative to the client's test base URL, with or without a leading slash) and sends nothing.
	/// </summary>
	public static async Task ShouldBeRefusedWhenReadOnlyAsync<TClient>(Func<TClient, CancellationToken, Task> call, string method, string path)
		where TClient : BeyondTrustClientBase
	{
		var stub = new StubHandler();
		using var client = TestClient.Create<TClient>(stub, o => o.IsReadOnly = true);

		var thrown = await FluentActions.Awaiting(() => call(client, TestContext.Current.CancellationToken)).Should().ThrowAsync<BeyondTrustReadOnlyException>();
		thrown.Which.Method.Should().Be(method);
		thrown.Which.Path.Should().Be(TestClient.BaseUrlOf<TClient>() + path.TrimStart('/'));
		stub.Calls.Should().BeEmpty();
		stub.AuthorityCalls.Should().BeEmpty("a refused request does not even sign in");
	}

	/// <summary>
	/// Asserts that a read-only client sends <paramref name="call"/>, a read-only operation, exactly once, and returns what
	/// it read.
	/// </summary>
	public static async Task<T> ReadWhenReadOnlyAsync<TClient, T>(Func<TClient, CancellationToken, Task<T>> call, string response)
		where TClient : BeyondTrustClientBase
	{
		var stub = TestClient.Stub(response);
		using var client = TestClient.Create<TClient>(stub, o => o.IsReadOnly = true);
		var result = await call(client, TestContext.Current.CancellationToken);
		stub.Calls.Should().ContainSingle();
		return result;
	}
}
