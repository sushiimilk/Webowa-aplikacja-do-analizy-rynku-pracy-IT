namespace RynekIT.SalaryEstimator;

public sealed record EstimationReport(int KnownSalaries, int HiddenSalaries, double BaselineMae, double ModelMae);