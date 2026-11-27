using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sufficit.Gateway.ReceitaNet.Parameters;
using Sufficit.Gateway.ReceitaNet.Responses;
using System;
using System.Collections.Generic;
using System.Text.Json;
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

        public async Task<ContractResponse> GetContract(GetContractParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            logger.LogTrace("get client by contract: {contract}, document: {document}, phone: {phone}", 
                parameters.ContractId, 
                parameters.Document,
                parameters.Phone);

            using var message = CreateRequest("clientes", parameters, token);
            return await Request<ContractResponse>(message, cancellationToken);
        }

        public async Task<NotifyResponse> PaymentNotification(ContractAndContactParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            logger.LogTrace("payment notification by contract: {contract}, contact: {contact}", 
                parameters.ContractId, 
                parameters.Contact);

            using var message = CreateRequest("notificacao-pagamento", parameters, token);
            return await Request<NotifyResponse>(message, cancellationToken);
        }

        public async Task<ChargeResponse> ChargeNotification(ChargeNotificationParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            logger.LogTrace("charge notification by contract: {contract}, contact: {contact}, channel: {channel}", 
                parameters.ContractId,
                parameters.Contact,
                parameters.Channel);

            using var message = CreateRequest("boletos", parameters, token);
            return await Request<ChargeResponse>(message, cancellationToken, readBadRequestBody: true, badRequestMessage: "bad request");
        }

        public async Task<ConnectionStatusResponse> GetConnectionStatus(ContractAndContactParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            logger.LogTrace("get connection status by contract: {contract}, contact: {contact}", 
                parameters.ContractId, 
                parameters.Contact);

            using var message = CreateRequest("verificar-acesso", parameters, token);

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
        public async Task<TicketResponse> Ticket(TicketParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            if (parameters.ContractId.GetValueOrDefault() <= 0)
                throw new ArgumentException("A positive contract ID is required to open a ticket.", nameof(parameters));
            if (string.IsNullOrWhiteSpace(parameters.Reason))
                throw new ArgumentException("A reason is required to open a ticket.", nameof(parameters));

            logger.LogTrace("open ticket by contract: {contract}, contact: {contact}, kind: {kind}, reason: {reason}", 
                parameters.ContractId,
                parameters.Contact,
                parameters.Kind,
                parameters.Reason);

            using var message = CreateRequest("abertura-chamado", parameters, token);
            return await Request<TicketResponse>(message, cancellationToken,
                htmlNotFoundMessage: "ReceitaNet ticket opening returned HTTP 404 (HTML)");
        }

        /// <summary>
        /// Update a recording for a ticket
        /// </summary>
        public async Task<RecordingResponse> Recording(RecordingParameters parameters, string token, CancellationToken cancellationToken = default)
        {
            logger.LogTrace("update ticket recording by ticket: {ticket}, extension: {extension}, recording: {recording}, finalize: {finalize}", 
                parameters.TicketId,
                parameters.Extension,
                parameters.Recording,
                parameters.Finalize);

            using var message = CreateRequest("chamado-gravacao", parameters, token);
            return await Request<RecordingResponse>(message, cancellationToken);
        }

        public async Task<IEnumerable<OpenTicket>> ListTickets(int clientId, string token, CancellationToken cancellationToken = default)
        {
            if (clientId <= 0)
                throw new ArgumentOutOfRangeException(nameof(clientId));

            using var message = CreateRequest("chamados", new { idCliente = clientId }, token);
            return await RequestMany<OpenTicket>(message, cancellationToken);
        }

        private HttpRequestMessage CreateRequest<T>(string route, T parameters, string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                throw new ArgumentException("A ReceitaNet token is required.", nameof(token));

            var body = JsonSerializer.SerializeToNode(parameters, jsonOptions)!.AsObject();
            if (body["app"] == null)
                body["app"] = APPLICATION;
            body["token"] = token;

            return new HttpRequestMessage(HttpMethod.Post, new Uri(route, UriKind.Relative))
            {
                Content = JsonContent.Create(body, options: jsonOptions)
            };
        }
    }
}
