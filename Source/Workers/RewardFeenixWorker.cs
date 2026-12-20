namespace PEMC.Workers;

public sealed class RewardFeenixWorker : SummonWorker
{
    protected override string IncidentName => "FeenixPasses";
    protected override string FailureKey => "FeenixSummonFail";
}
