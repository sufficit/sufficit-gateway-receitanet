using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Sufficit.Gateway.ReceitaNet
{
    public class ProtectedApiQueryTokenHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (ShouldAuthenticate(request)) 
            {
                var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri?.Query ?? string.Empty);
                var token = query["token"];
                if (string.IsNullOrWhiteSpace(token) && !await HasBodyToken(request.Content, cancellationToken))
                    throw new Exception("missing token");
            }

            // Proceed calling the inner handler, that will actually send the request
            // to our protected api
            return await base.SendAsync(request, cancellationToken);
        }

        private static async Task<bool> HasBodyToken(HttpContent? content, CancellationToken cancellationToken)
        {
            if (!string.Equals(content?.Headers.ContentType?.MediaType, "application/json", StringComparison.OrdinalIgnoreCase))
                return false;

            try
            {
#if NET5_0_OR_GREATER
                string body = await content!.ReadAsStringAsync(cancellationToken);
#else
                cancellationToken.ThrowIfCancellationRequested();
                string body = await content!.ReadAsStringAsync();
#endif
                using var document = JsonDocument.Parse(body);
                return document.RootElement.ValueKind == JsonValueKind.Object &&
                    document.RootElement.TryGetProperty("token", out var token) &&
                    token.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(token.GetString());
            }
            catch (JsonException)
            {
                return false;
            }
        }

        protected bool ShouldAuthenticate(HttpRequestMessage request)
        {
            switch (request.RequestUri?.AbsolutePath)
            {
                // case "/contact":
                default: return true;
            }
        }
    }
}
