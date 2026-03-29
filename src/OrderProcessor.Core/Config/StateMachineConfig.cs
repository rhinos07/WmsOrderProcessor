namespace OrderProcessor.Core.Config;

public class StateMachineConfig
{
    public List<StateConfig> States { get; init; } = [];
    public List<TransitionConfig> Transitions { get; init; } = [];
}
