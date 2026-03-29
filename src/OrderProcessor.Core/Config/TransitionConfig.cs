namespace OrderProcessor.Core.Config;

public record TransitionConfig(
    string From,
    string To,
    int Priority = 0,
    List<GuardRef>? Guards = null
);
