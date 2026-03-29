namespace OrderProcessor.Core.Config;

public record GuardRef(
    string Name,
    Dictionary<string, string>? Parameters = null
);
