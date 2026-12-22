using System.ClientModel;
using System.Runtime.CompilerServices;
using OpenAI.Chat;
using SalesPitch.WebApp.Models;

namespace SalesPitch.WebApp.Services;

public class SalesPitchService(ChatClient chatClient) : ISalesPitchService
{
    public async Task<string> GenerateSalesPitchAsync(SalesPitchRequest request, CancellationToken cancellationToken = default)
    {
        ChatCompletion completion = await chatClient.CompleteChatAsync(GetMessages(request), cancellationToken: cancellationToken);

        string pitch = string.Concat(completion.Content.Select(part => part.Text));

        return pitch.Length > 0 && completion.FinishReason == ChatFinishReason.Stop
            ? pitch
            : throw Incomplete(completion.FinishReason);
    }

    public Task<IAsyncEnumerable<string>> GenerateSalesPitchStreamAsync(SalesPitchRequest request, CancellationToken cancellationToken = default)
        => Task.FromResult(StreamResponse(request, cancellationToken));

    private async IAsyncEnumerable<string> StreamResponse(SalesPitchRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        AsyncCollectionResult<StreamingChatCompletionUpdate> updates =
            chatClient.CompleteChatStreamingAsync(GetMessages(request), cancellationToken: cancellationToken);

        ChatFinishReason? finishReason = null;

        await foreach (StreamingChatCompletionUpdate update in updates)
        {
            finishReason ??= update.FinishReason;

            foreach (ChatMessageContentPart part in update.ContentUpdate)
            {
                if (!string.IsNullOrEmpty(part.Text))
                {
                    yield return part.Text;
                }
            }
        }

        // The SDK does not throw when OpenAI reports an error inside a started stream.
        if (finishReason != ChatFinishReason.Stop)
        {
            throw Incomplete(finishReason);
        }
    }

    private static InvalidOperationException Incomplete(ChatFinishReason? finishReason)
        => new($"The pitch is incomplete ({finishReason?.ToString() ?? "stream interrupted"}).");

    private static ChatMessage[] GetMessages(SalesPitchRequest request)
        => [new SystemChatMessage(GetSystemMessage()), new UserChatMessage(GetUserPrompt(request))];

    private static string GetSystemMessage()
    {
        return "As an expert copywriter, your task is to develop an enticing sales pitch for the product mentioned below.";
    }

    private static string GetUserPrompt(SalesPitchRequest request)
    {
        return $"""
            The structure should be based on the {request.Framework.DisplayName()} framework. 
            Your focus should predominantly be on highlighting the product's challenges and advantages, 
            using compelling headlines to draw in the audience.
            The output must be print-ready without any instructions.
            Write the whole pitch in {request.Language}, including the headlines and any wording taken from the framework.

            Product Details:
            Name : {request.Product}
            Price : {request.Price}
            Features : {request.Features}
            Benefits : {request.Benefits}

            Your expected output should be a detailed sales pitch, ideally between 500 and 750 words,
            which meets the following criteria:

            Uses the {request.Framework} framework effectively.
            Draws attention to both problems the product solves and its benefits.
            Incorporates catchy headlines at relevant intervals throughout the pitch.
            Is formatted and ready for print, devoid of any further instructions.
            Please emulate the style of a seasoned advertising executive in your writing,
            and keep the tone professional yet engaging.

            Remember, the objective is to convince potential customers to invest in the product, 
            not just provide information about it. Your pitch should make them feel that the product is a solution 
            to their problems and a significant enhancement to their lives.
            """;
    }
}