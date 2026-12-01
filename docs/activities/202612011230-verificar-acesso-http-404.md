# ReceitaNet `verificar-acesso` also returns HTTP 404 for any `contrato`

On 2026-12-01, a TEC SOLUTIONS caller test (context `896df946-3095-41e5-8395-4e11ad562b0b`, gateway option `2cc7b25d-985f-43fd-8d7e-ddfb41f206ec`) found contract 1074568 by document. After that, `verificar-acesso` returned 404 HTML. `ContinueOnStatusError` kept the flow going. `abertura-chamado` then failed with the same 404 HTML, and the flow went to the time condition, so the caller still reached the attendant.

Read-only probes with two tokens (TEC SOLUTIONS and the `Enterprise` gateway) returned the same results. Any body that carries `contrato`, as an integer or as a string, returns 404 HTML. A body without `contrato`, or one using `contratoId`, `idContrato` or `cpfcnpj`, returns 200 "Cliente Online" for the same default client every time. The vendor appears to ignore unknown fields and to fall back to a default record.

**Hazard:** `abertura-chamado` with only `app` and `token` CREATES a real ticket on that default client. Ticket 4747771 was created this way on 27/11, and ticket 4751351 (protocol 20261201122048, contract 300548, TEC SOLUTIONS base) on 01/12 by a manual probe. Never probe the opening route without a valid `contrato`. The gateway already refuses to send without a positive contract.

The vendor was followed up in the 27/11 thread, with a request to cancel both tickets.

Also fixed: apoint-voip, where `sufficit-gateway-receitanet-local` runs since 27/11, had an empty `sounds/pt_br/gateway`. Every prompt fell back to TTS. The 72 files under `gateway/receitanet` were copied from eveo-voip.

[Previous 404 investigation](202611271557-ticket-http-404.md)
