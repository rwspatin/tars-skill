using System.Globalization;

// dotnet run -- quote|label|days <carrier> <from> <to> <kg>
// dotnet run -- track <carrier> <code>
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var service = new ShippingService(new CorreiosClient(), new FedexClient(), new DhlClient(), "ACME");
try
{
    Console.WriteLine(args[0] switch
    {
        "quote" => service.Quote(args[1], ReadParcel()).ToString("0.00"),
        "label" => service.CreateLabel(args[1], ReadParcel()),
        "days" => service.DeliveryDays(args[1], ReadParcel()).ToString(),
        "track" => service.TrackingUrl(args[1], args[2]),
        _ => "usage: quote|label|days|track",
    });
    return 0;
}
catch (CarrierException error)
{
    Console.WriteLine($"error: {error.Message}");
    return 1;
}

Parcel ReadParcel() => new(args[2], args[3], decimal.Parse(args[4]));
