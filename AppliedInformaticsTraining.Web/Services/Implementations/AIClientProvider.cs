using Anthropic;
using AppliedInformaticsTraining.Web.Helpers;
using Microsoft.Extensions.Options;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

/// <summary>
/// Holds one AnthropicClient for the whole application (registered as a singleton) so HTTP connections are reused.
/// Client is null when AI is disabled or no API key is configured.
/// </summary>
public sealed class AIClientProvider : IDisposable
{
    public AIClientProvider(IOptions<AIOptions> options, IConfiguration config)
    {
        var opt = options.Value;
        var apiKey = !string.IsNullOrWhiteSpace(opt.ApiKey) ? opt.ApiKey : config["ANTHROPIC_API_KEY"];
        if (opt.Enabled && !string.IsNullOrWhiteSpace(apiKey))
        {
            Client = new AnthropicClient { ApiKey = apiKey, Timeout = TimeSpan.FromSeconds(Math.Max(10, opt.TimeoutSeconds)) };
        }
    }

    public AnthropicClient? Client { get; }

    public void Dispose() => (Client as IDisposable)?.Dispose();
}
