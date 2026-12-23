public record Parcel(string FromState, string ToState, decimal WeightKg);

public class CarrierException(string message) : Exception(message);

// Stand-ins for the real carrier SDKs.
public class CorreiosClient { public string Post(string body) => $"BR{Math.Abs(Hash.Of(body)) % 1_000_000:D6}"; }
public class FedexClient { public string Submit(string account, string body) => $"FX-{account}-{Math.Abs(Hash.Of(body)) % 1_000_000:D6}"; }
public class DhlClient { public string Book(string body) => $"DHL{Math.Abs(Hash.Of(body)) % 1_000_000:D6}"; }
public class LoggiClient { public string Create(string body) => $"LG{Math.Abs(Hash.Of(body)) % 1_000_000:D6}"; }

public static class Hash
{
    public static int Of(string text)
    {
        var hash = 17;
        foreach (var c in text) hash = unchecked(hash * 31 + c);
        return hash == int.MinValue ? 0 : hash;
    }
}
