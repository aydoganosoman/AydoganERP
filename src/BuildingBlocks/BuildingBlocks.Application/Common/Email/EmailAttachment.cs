namespace BuildingBlocks.Application.Common.Email;

/// <summary>Represents a binary file attachment for an outbound email.</summary>
public sealed record EmailAttachment(string FileName, string ContentType, byte[] Content);
