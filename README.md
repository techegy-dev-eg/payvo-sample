# Payvo sample (.NET 8)

A very small ASP.NET Core sample that takes a 1 EGP payment through [Payvo](https://payvo.site/docs):
the payment page, a server-side call to Payvo's check endpoint, and the callback endpoint Payvo calls after a match.

## What to fill in

Open `appsettings.json` and fill the `Payvo` section:

| Key | What to put |
| --- | --- |
| `StoreId` | Your Payvo store ID. It is public: it is injected into the page for the wallet script. |
| `ApiKey` | Your store API key. Server-side only. It is used for the check call and to validate the callback. |
| `BaseUrl` | `https://payvo.site` (leave it as is). |
| `CallbackUrl` | Your public callback URL, e.g. `https://your-host/api/payvo/callback`. Save the same URL in your Payvo store settings. |

Nothing else needs changing.

## Run it

```bash
dotnet run
```

The page is at `http://localhost:5000` (or whatever port the console prints).

## Test the whole cycle

1. Open the page. It shows the Payvo wallet numbers and the amount fixed at 1 EGP.
2. Send 1 EGP from your wallet to one of those numbers.
3. Enter the wallet number you sent from and the amount, then click Pay.
4. The server calls `POST https://payvo.site/api/deposits/check` with `store_id`, `api_key`, `phone`, `amount`, `user_name` and `invoice_id`, and the page shows the result.
   `{"status":"success", ...}` means Payvo matched the transfer. `TRANSACTION_NOT_FOUND` means it did not match yet (wait a few minutes and try again).
5. If it matched, Payvo calls your callback URL with the same `api_key` as `key` and `action=addPayment`. The callback endpoint logs the fields and answers `{"status":"success"}`.

The callback needs a public URL. On your machine, expose the app with a tunnel (for example `ngrok http 5000`) and save the tunnel URL plus `/api/payvo/callback` in the Payvo store settings.

## Endpoints

| Route | What it does |
| --- | --- |
| `GET /` | The payment page. |
| `POST /api/pay` | Called by the page. Calls Payvo's check endpoint with the API key and returns Payvo's JSON unchanged. |
| `POST /api/payvo/callback` | Called by Payvo after a match. Validates `key` against `Payvo:ApiKey` and returns `{"status":"success"}`. |

Request body for `/api/pay`:

```json
{ "method": "wallet", "phone": "01xxxxxxxxx", "amount": 1, "userName": "demo-user" }
```

For InstaPay send `{ "method": "instapay", "reference": "123456", "amount": 1, "userName": "demo-user" }`.

## Notes

- The API key stays on the server. It is never written into the HTML or the JavaScript.
- **Keep your key out of this public repo.** The repo is public. If you fill `Payvo:ApiKey` in `appsettings.json` and commit it, the key is public. Fill it locally only, or use user secrets: `dotnet user-secrets set "Payvo:ApiKey" "YOUR_KEY"` (add a `UserSecretsId` to the csproj first).
- The sample credits nobody. In `POST /api/payvo/callback`, add your customer's balance using `invoice_id` so a retried callback cannot credit twice.
- Wallet matching is sender wallet number + amount, so the store currency should be EGP if you want the 1 EGP price to match exactly. InstaPay matches on the reference.
- Nothing here is production code: no authentication, no database, no retry handling.
