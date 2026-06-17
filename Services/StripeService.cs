using QosmicAccounts.Data;
using QosmicAccounts.Models.Entities;
using Stripe;

namespace QosmicAccounts.Services;

public class StripeService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public StripeService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public record PaymentIntentResult(string ClientSecret, string PaymentIntentId);

    public async Task<PaymentIntentResult> CreatePaymentIntentAsync(decimal amount, string currency, Guid invoiceId, Guid customerId, Guid firmId)
    {
        StripeConfiguration.ApiKey = _config["Stripe:SecretKey"];

        var invoice = await _db.Invoices.FindAsync(invoiceId);
        if (invoice == null) throw new Exception("Invoice not found");

        var customer = await _db.Customers.FindAsync(customerId);
        if (customer == null) throw new Exception("Customer not found");

        var options = new PaymentIntentCreateOptions
        {
            Amount = (long)(amount * 100), // convert to cents
            Currency = currency.ToLower(),
            Metadata = new Dictionary<string, string>
            {
                { "invoiceId", invoiceId.ToString() },
                { "customerId", customerId.ToString() },
                { "firmId", firmId.ToString() }
            },
            Description = $"Invoice {invoice.InvoiceNumber} - {customer.Name}"
        };

        var service = new PaymentIntentService();
        var intent = await service.CreateAsync(options);

        return new PaymentIntentResult(intent.ClientSecret!, intent.Id);
    }

    public async Task<bool> HandleWebhookAsync(string payload, string signature)
    {
        StripeConfiguration.ApiKey = _config["Stripe:SecretKey"];
        var webhookSecret = _config["Stripe:WebhookSecret"];

        try
        {
            var stripeEvent = EventUtility.ConstructEvent(payload, signature, webhookSecret);

            if (stripeEvent.Type == "payment_intent.succeeded")
            {
                var intent = stripeEvent.Data.Object as PaymentIntent;
                if (intent != null && intent.Metadata.TryGetValue("invoiceId", out var invoiceIdStr) && Guid.TryParse(invoiceIdStr, out var invoiceId))
                {
                    var invoice = await _db.Invoices.FindAsync(invoiceId);
                    if (invoice != null)
                    {
                        invoice.Status = "Paid";
                        invoice.PaidAt = DateTime.UtcNow;
                        await _db.SaveChangesAsync();
                    }

                    // Record the payment
                    if (intent.Metadata.TryGetValue("customerId", out var custIdStr) && Guid.TryParse(custIdStr, out var custId))
                    {
                        var payment = new Payment
                        {
                            FirmId = Guid.Parse(intent.Metadata["firmId"]),
                            InvoiceId = invoiceId,
                            CustomerId = custId,
                            Amount = intent.Amount / 100m,
                            PaymentMethod = "Stripe",
                            StripePaymentIntentId = intent.Id,
                            RecordedByUserId = Guid.Parse(intent.Metadata["firmId"]) // system
                        };
                        _db.Payments.Add(payment);
                        await _db.SaveChangesAsync();
                    }
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    public string GetPublishableKey() => _config["Stripe:PublishableKey"] ?? "";
}