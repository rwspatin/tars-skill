public class ShippingService(CorreiosClient correios, FedexClient fedex, DhlClient dhl, string fedexAccount)
{
    public decimal Quote(string carrier, Parcel parcel)
    {
        switch (carrier)
        {
            case "correios":
                if (parcel.WeightKg > 30) throw new CarrierException("correios: max 30 kg");
                return parcel.FromState == parcel.ToState ? 15m + 2m * parcel.WeightKg : 25m + 4m * parcel.WeightKg;
            case "fedex":
                if (parcel.WeightKg > 68) throw new CarrierException("fedex: max 68 kg");
                return Math.Max(40m, 9m * parcel.WeightKg);
            case "dhl":
                if (parcel.WeightKg > 70) throw new CarrierException("dhl: max 70 kg");
                return 35m + 7.5m * Math.Ceiling(parcel.WeightKg);
            default:
                throw new CarrierException($"unknown carrier: {carrier}");
        }
    }

    public string CreateLabel(string carrier, Parcel parcel)
    {
        Quote(carrier, parcel); // rejects parcels the carrier does not take
        var body = $"{parcel.FromState}>{parcel.ToState}:{parcel.WeightKg}";
        switch (carrier)
        {
            case "correios": return correios.Post(body);
            case "fedex": return fedex.Submit(fedexAccount, body);
            case "dhl": return dhl.Book(body.ToLowerInvariant());
            default: throw new CarrierException($"unknown carrier: {carrier}");
        }
    }

    public string TrackingUrl(string carrier, string code)
    {
        switch (carrier)
        {
            case "correios": return $"https://rastreamento.correios.com.br/{code}";
            case "fedex": return $"https://www.fedex.com/track?n={code}";
            case "dhl": return $"https://www.dhl.com/track/{code.ToLowerInvariant()}";
            default: throw new CarrierException($"unknown carrier: {carrier}");
        }
    }

    public int DeliveryDays(string carrier, Parcel parcel)
    {
        switch (carrier)
        {
            case "correios": return parcel.FromState == parcel.ToState ? 3 : 8;
            case "fedex": return 2;
            case "dhl": return parcel.WeightKg > 20 ? 4 : 3;
            default: throw new CarrierException($"unknown carrier: {carrier}");
        }
    }
}
