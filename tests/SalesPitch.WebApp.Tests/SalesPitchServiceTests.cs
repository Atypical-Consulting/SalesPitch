using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;
using System.Text;
using System.Text.Json;
using OpenAI;
using OpenAI.Chat;
using SalesPitch.WebApp.Models;
using SalesPitch.WebApp.Services;
using Xunit;

namespace SalesPitch.WebApp.Tests;

public class SalesPitchServiceTests
{
    private const string Completion = """
        {"id":"1","object":"chat.completion","created":1,"model":"m","choices":[{"index":0,"finish_reason":"stop","message":{"role":"assistant","content":"Buy it."}}]}
        """;

    private const string Stream = """
        data: {"id":"1","object":"chat.completion.chunk","created":1,"model":"m","choices":[{"index":0,"delta":{"role":"assistant","content":"Buy"}}]}

        data: {"id":"1","object":"chat.completion.chunk","created":1,"model":"m","choices":[{"index":0,"delta":{"content":" it."},"finish_reason":"stop"}]}

        data: [DONE]


        """;

    private const string Error = """{"error":{"message":"Incorrect API key","type":"invalid_request_error","code":"invalid_api_key"}}""";

    private static readonly SalesPitchRequest s_request = new()
    {
        Product = "Widget",
        Price = "10 EUR",
        Features = "Small",
        Benefits = "Fast"
    };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Returns_the_text_of_the_completion()
    {
        OpenAiStub stub = new(HttpStatusCode.OK, "application/json", Completion);

        Assert.Equal("Buy it.", await stub.Service().GenerateSalesPitchAsync(s_request, Token));
        Assert.Contains("Widget", stub.RequestBody);
    }

    [Theory]
    [InlineData("Buy it.", "")]
    [InlineData("\"finish_reason\":\"stop\"", "\"finish_reason\":\"length\"")]
    public async Task Reports_an_empty_or_truncated_completion(string text, string replacement)
    {
        OpenAiStub stub = new(HttpStatusCode.OK, "application/json", Completion.Replace(text, replacement));

        await Assert.ThrowsAsync<InvalidOperationException>(() => stub.Service().GenerateSalesPitchAsync(s_request, Token));
    }

    [Fact]
    public async Task Reports_a_stream_that_ends_before_the_pitch_is_complete()
    {
        const string interrupted = """
            data: {"id":"1","object":"chat.completion.chunk","created":1,"model":"m","choices":[{"index":0,"delta":{"content":"Buy"}}]}

            data: {"error":{"message":"server overloaded"}}

            data: [DONE]


            """;
        SalesPitchService service = new OpenAiStub(HttpStatusCode.OK, "text/event-stream", interrupted).Service();

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await foreach (string _ in await service.GenerateSalesPitchStreamAsync(s_request, Token))
            {
            }
        });
    }

    [Fact]
    public async Task Stops_the_stream_when_cancelled()
    {
        SalesPitchService service = new OpenAiStub(HttpStatusCode.OK, "text/event-stream", Stream).Service();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (string _ in await service.GenerateSalesPitchStreamAsync(s_request, new CancellationToken(canceled: true)))
            {
            }
        });
    }

    [Fact]
    public async Task Describes_the_Pixar_structure_in_the_prompt()
    {
        OpenAiStub stub = new(HttpStatusCode.OK, "application/json", Completion);

        await stub.Service().GenerateSalesPitchAsync(new SalesPitchRequest { Framework = SalesPitchFramework.Pixar }, Token);

        string prompt = JsonDocument.Parse(stub.RequestBody).RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!;
        Assert.Contains("Once upon a time… Every day… One day… Because of that… Because of that… Until finally…", prompt);
    }

    [Theory]
    [InlineData(SupportedLanguage.English)]
    [InlineData(SupportedLanguage.French)]
    [InlineData(SupportedLanguage.German)]
    [InlineData(SupportedLanguage.Spanish)]
    public async Task Asks_for_the_pitch_in_the_selected_language(SupportedLanguage language)
    {
        OpenAiStub stub = new(HttpStatusCode.OK, "application/json", Completion);

        await stub.Service().GenerateSalesPitchAsync(new SalesPitchRequest { Language = language }, Token);

        Assert.Contains($"Write the whole pitch in {language}", stub.RequestBody);
    }

    [Fact]
    public void Every_framework_has_a_display_name()
        => Assert.All(Enum.GetValues<SalesPitchFramework>(), framework => Assert.NotEmpty(framework.DisplayName()));

    [Fact]
    public async Task Streams_the_chunks_in_order()
    {
        OpenAiStub stub = new(HttpStatusCode.OK, "text/event-stream", Stream);
        List<string> chunks = [];

        await foreach (string chunk in await stub.Service().GenerateSalesPitchStreamAsync(s_request, Token))
        {
            chunks.Add(chunk);
        }

        Assert.Equal(["Buy", " it."], chunks);
        Assert.Contains("expert copywriter", stub.RequestBody);
        Assert.Contains("Widget", stub.RequestBody);
    }

    [Fact]
    public async Task Reports_an_API_error_to_the_caller()
    {
        SalesPitchService service = new OpenAiStub(HttpStatusCode.Unauthorized, "application/json", Error).Service();

        await Assert.ThrowsAsync<ClientResultException>(() => service.GenerateSalesPitchAsync(s_request, Token));
        ClientResultException error = await Assert.ThrowsAsync<ClientResultException>(async () =>
        {
            await foreach (string _ in await service.GenerateSalesPitchStreamAsync(s_request, Token))
            {
            }
        });
        Assert.Contains("Incorrect API key", error.Message);
    }

    private sealed class OpenAiStub(HttpStatusCode status, string contentType, string body) : HttpMessageHandler
    {
        public string RequestBody { get; private set; } = "";

        public SalesPitchService Service() => new(new ChatClient(
            "test-model",
            new ApiKeyCredential("test"),
            new OpenAIClientOptions { Transport = new HttpClientPipelineTransport(new HttpClient(this)) }));

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, contentType) };
        }
    }
}
