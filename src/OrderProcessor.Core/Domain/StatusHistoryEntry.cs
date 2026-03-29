namespace OrderProcessor.Core.Domain;

public record StatusHistoryEntry(string State, DateTime ChangedAt, string? Comment);
