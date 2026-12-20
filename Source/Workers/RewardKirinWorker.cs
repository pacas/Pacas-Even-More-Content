namespace PEMC.Workers;

public sealed class RewardKirinWorker : SummonWorker
{
    protected override string IncidentName => "IcicatPasses";
    protected override string FailureKey => "KirinSummonFail";
}
