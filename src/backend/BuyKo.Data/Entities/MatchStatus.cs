namespace BuyKo.Data.Entities;

/// <summary>Where an offer is in matching to a normalized product (column <c>offers.match_status</c>).</summary>
public enum MatchStatus
{
    /// <summary>Waiting to be matched.</summary>
    Pending,

    /// <summary>Matched automatically.</summary>
    Auto,

    /// <summary>Matched or checked by a person.</summary>
    Confirmed,

    /// <summary>Not this product, or not shown at all.</summary>
    Rejected,
}
