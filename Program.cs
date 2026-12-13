var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

// The sample page. The store id is injected here; the API key never leaves the server.
app.MapGet("/", (IConfiguration config) =>
{
    var file = Path.Combine(app.Environment.ContentRootPath, "wwwroot", "index.html");
    var html = File.ReadAllText(file).Replace("__PAYVO_STORE_ID__", config["Payvo:StoreId"] ?? "");
    return Results.Content(html, "text/html");
});

// The page posts here. The server calls Payvo's check endpoint with the API key.
app.MapPost("/api/pay", async (PayRequest req, IConfiguration config) =>
{
    var storeId = config["Payvo:StoreId"] ?? "";
    var apiKey = config["Payvo:ApiKey"] ?? "";
    var baseUrl = (config["Payvo:BaseUrl"] ?? "https://payvo.site").TrimEnd('/');

    if (storeId == "" || apiKey == "")
        return Results.Json(new { status = "error", error = "NOT_CONFIGURED", message = "Fill Payvo:StoreId and Payvo:ApiKey in appsettings.json" });

    if (req.Amount <= 0)
        return Results.Json(new { status = "error", error = "INVALID_AMOUNT", message = "amount must be greater than 0" });

    var payload = new Dictionary<string, object?>
    {
        ["store_id"] = storeId,
        ["api_key"] = apiKey,
        ["amount"] = req.Amount,
        ["user_name"] = string.IsNullOrWhiteSpace(req.UserName) ? "demo-user" : req.UserName,
        // Your own order id. Payvo returns the same value in the callback, so use it to credit once only.
        ["invoice_id"] = "INV-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")
    };

    if (string.Equals(req.Method, "instapay", StringComparison.OrdinalIgnoreCase))
    {
        payload["payment_method"] = "instapay";
        payload["reference"] = req.Reference;
    }
    else
    {
        payload["phone"] = req.Phone;
    }

    var response = await http.PostAsJsonAsync($"{baseUrl}/api/deposits/check", payload);
    var body = await response.Content.ReadAsStringAsync();
    return Results.Content(body, "application/json");
});

// Payvo calls this URL after a successful match. Save it in the store settings as the callback URL.
app.MapPost("/api/payvo/callback", async (HttpRequest request, IConfiguration config, ILogger<Program> log) =>
{
    var form = await request.ReadFormAsync();
    var expectedKey = config["Payvo:ApiKey"] ?? "";
    var key = form["key"].ToString();

    if (expectedKey == "" || key != expectedKey)
    {
        log.LogWarning("Payvo callback rejected: bad key, invoice {Invoice}", form["invoice_id"].ToString());
        return Results.Json(new { status = "fail", error = "invalid key" });
    }

    var invoiceId = form["invoice_id"].ToString();
    var username = form["username"].ToString();
    var paidAmount = form["paid_amount"].ToString();
    var from = form["from"].ToString();

    // TODO: add the balance to your customer here. Credit invoiceId once only (callbacks can be retried).
    log.LogInformation("Payvo callback: invoice={Invoice} user={User} paid={Paid} from={From}", invoiceId, username, paidAmount, from);

    return Results.Json(new { status = "success" });
});

app.Run();

record PayRequest(string? Method, string? Phone, string? Reference, decimal Amount, string? UserName);
