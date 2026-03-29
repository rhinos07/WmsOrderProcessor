namespace OrderProcessor.Core.Config;

public record StateConfig(string Id, bool IsInitial = false, bool IsFinal = false);
