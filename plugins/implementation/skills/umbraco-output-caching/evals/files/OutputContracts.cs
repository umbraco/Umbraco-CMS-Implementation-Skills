namespace Acme.CachingEval;

public interface IRenderExecutionProbe
{
    int RazorRenderCount { get; }

    int DeliveryApiRenderCount { get; }
}

public sealed record CacheObservation(bool Preview, bool AuthenticatedMember, string? CultureCookie, string QueryString);
