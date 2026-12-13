namespace AddisEats.Api.Models.Dtos;

/// <summary>Information about a successfully stored photo.</summary>
public sealed record PhotoUploadResponse(int ResourceId, string OriginalName);
