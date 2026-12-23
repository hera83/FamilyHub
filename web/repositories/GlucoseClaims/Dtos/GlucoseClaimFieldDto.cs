namespace web.Repositories.GlucoseClaims.Dtos;

/// <summary>One field the claim form would send: its label and its value as the form shows it.</summary>
public sealed record GlucoseClaimFieldDto(string Label, string Value);
