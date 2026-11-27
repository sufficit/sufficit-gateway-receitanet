using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sufficit.Gateway.ReceitaNet.Parameters;
using Sufficit.Gateway.ReceitaNet.Responses;
using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Sufficit.Gateway.ReceitaNet
{
    public class APIClientService : ControllerSection
    {
        public const string APPLICATION = "ura";
        private const string ContractNotFoundMessage = "contract not found";

        public APIClientService(IOptionsMonitor<GatewayOptions> ioptions, IHttpClientFactory clientFactory, ILogger<APIClientService> logger)
            : base(ioptions, clientFactory, logger, Json.Options)
        {     
            logger.LogTrace("Sufficit ReceitaNet Gateway API Client Service instantiated with base address: {baseurl}", options.BaseUrl);
        }

        public Task<ContractResponse> GetContract(GetContractParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            Prepare(parameters);

            logger.LogTrace("get client by contract: {contract}, document: {document}, phone: {phone}", 
                parameters.ContractId, 
                parameters.Document,
                parameters.Phone);

            var query = System.Web.HttpUtility.ParseQueryString(string.Empty);
            query["token"] = token;

            var uri = new Uri($"clientes?{query}", UriKind.Relative);
            var message = new HttpRequestMessage(HttpMethod.Post, uri);
            message.Content = JsonContent.Create(parameters, null, jsonOptions);
            return Request<ContractResponse>(message, cancellationToken);
        }

        public Task<NotifyResponse> PaymentNotification(ContractAndContactParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            Prepare(parameters);

            logger.LogTrace("payment notification by contract: {contract}, contact: {contact}", 
                parameters.ContractId, 
                parameters.Contact);

            var query = System.Web.HttpUtility.ParseQueryString(string.Empty);
            query["token"] = token;

            var uri = new Uri($"notificacao-pagamento?{query}", UriKind.Relative);
            var message = new HttpRequestMessage(HttpMethod.Post, uri);
            message.Content = JsonContent.Create(parameters, null, jsonOptions);
            return Request<NotifyResponse>(message, cancellationToken);
        }

        public Task<ChargeResponse> ChargeNotification(ChargeNotificationParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            Prepare(parameters);

            logger.LogTrace("charge notification by contract: {contract}, contact: {contact}, channel: {channel}", 
                parameters.ContractId,
                parameters.Contact,
                parameters.Channel);

            var query = System.Web.HttpUtility.ParseQueryString(string.Empty);
            query["token"] = token;

            var uri = new Uri($"boletos?{query}", UriKind.Relative);
            var message = new HttpRequestMessage(HttpMethod.Post, uri);
            message.Content = JsonContent.Create(parameters, null, jsonOptions);
            return Request<ChargeResponse>(message, cancellationToken, readBadRequestBody: true, badRequestMessage: "bad request");
        }

        public async Task<ConnectionStatusResponse> GetConnectionStatus(ContractAndContactParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            Prepare(parameters);

            logger.LogTrace("get connection status by contract: {contract}, contact: {contact}", 
                parameters.ContractId, 
                parameters.Contact);

            var query = System.Web.HttpUtility.ParseQueryString(string.Empty);
            query["token"] = token;

            var uri = new Uri($"verificar-acesso?{query}", UriKind.Relative);
            var message = new HttpRequestMessage(HttpMethod.Post, uri);
            message.Content = JsonContent.Create(parameters, null, jsonOptions);

            ConnectionStatusResponse? result = null;
            try
            {
                result = await Request<ConnectionStatusResponse>(message, cancellationToken, readNotFoundBody: false, notFoundMessage: ContractNotFoundMessage);
                if (!result.Success && !string.IsNullOrWhiteSpace(result.Message))
                {
                    if (LooksLikeControlledConnectionStatus(result))
                    {
                        logger.LogInformation("receitanet connection status for contract {contract}: {message}", parameters.ContractId, result.Message);
                    }
                    else
                    {
                        result.Exception = result.Exception == null
                            ? new Exception(result.Message)
                            : new Exception(result.Message, result.Exception);

                        logger.LogWarning(result.Exception, "receitanet connection status for contract {contract}: {message}", parameters.ContractId, result.Message);
                    }
                }

                return result;
            }
            catch (Exception ex) 
            {
                if (ex is HttpRequestException httpException)
                {
                    int statuscode;
                    #if NET5_0_OR_GREATER
                        statuscode = (int)httpException.StatusCode.GetValueOrDefault();
                    #else
                        statuscode = httpException.Message.ToLowerInvariant().Contains("server error") ? 500 : -1;
                    #endif

                    if (statuscode == 500)
                    {
                        ex = new MissingServerConfigurationException(parameters.ContractId.GetValueOrDefault(), ex);
                        logger.LogWarning(ex, "error on getting connection status, {message}", ex.Message);
                    }
                    else
                    {
                        logger.LogError(ex, "error ({code}) on getting connection status: {message}", statuscode, ex.Message);
                    }
                }

                return new ConnectionStatusResponse()
                {
                    Success = false,
                    Message = result?.Message,
                    Exception = ex
                };
            }
        }

        private static bool LooksLikeControlledConnectionStatus(ConnectionStatusResponse? response)
        {
            if (response == null)
                return false;

            return response.Status != ConnectionStatusResponse.ConnectionStatus.Unknown
                || response.ClientId > 0
                || response.EffectiveContractId > 0
                || !string.IsNullOrWhiteSpace(response.Title);
        }

        /// <summary>
        /// Open a ticket
        /// </summary>
        public Task<TicketResponse> Ticket(TicketParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            Prepare(parameters);

            logger.LogTrace("open ticket by contract: {contract}, contact: {contact}, kind: {kind}, reason: {reason}", 
                parameters.ContractId,
                parameters.Contact,
                parameters.Kind,
                parameters.Reason);

            var query = System.Web.HttpUtility.ParseQueryString(string.Empty);
            query["token"] = token;

            var uri = new Uri($"abertura-chamado?{query}", UriKind.Relative);
            var message = new HttpRequestMessage(HttpMethod.Post, uri);
            message.Content = JsonContent.Create(parameters, null, jsonOptions);
            return Request<TicketResponse>(message, cancellationToken,
                htmlNotFoundMessage: "ReceitaNet ticket opening returned HTTP 404 (HTML)");
        }

        /// <summary>
        /// Update a recording for a ticket
        /// </summary>
        public Task<RecordingResponse> Recording(RecordingParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            Prepare(parameters);

            logger.LogTrace("update ticket recording by ticket: {ticket}, extension: {extension}, recording: {recording}, finalize: {finalize}", 
                parameters.TicketId,
                parameters.Extension,
                parameters.Recording,
                parameters.Finalize);

            var query = System.Web.HttpUtility.ParseQueryString(string.Empty);
            query["token"] = token;

            var uri = new Uri($"chamado-gravacao?{query}", UriKind.Relative);
            var message = new HttpRequestMessage(HttpMethod.Post, uri);
            message.Content = JsonContent.Create(parameters, null, jsonOptions);
            return Request<RecordingResponse>(message, cancellationToken);
        }

        private static T Prepare<T>(T parameters) where T : RequestParameters
        {
            parameters.Application ??= APPLICATION;
            return parameters;
        }
    }
}
