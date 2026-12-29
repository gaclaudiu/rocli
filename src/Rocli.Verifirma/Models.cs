namespace Rocli.Verifirma;

public sealed record Company(
    long Cui,
    string Name,
    string Address,
    bool VatPayer,
    bool VatOnCollection,
    bool Inactive,
    bool SplitVat,
    bool EFactura,
    DateOnly? RegisteredOn);

public enum LookupStatus
{
    Found,
    NotFound,
    Invalid,
    Failed,
}

/// <summary>One output row: what was asked and what came back.</summary>
public sealed record LookupResult(string Input, long? Cui, LookupStatus Status, string Reason, Company? Company);
