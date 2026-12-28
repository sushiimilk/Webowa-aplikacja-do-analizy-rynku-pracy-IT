namespace RynekIT.SalaryEstimator;

public sealed class MedianBaseline
{
    private readonly Dictionary<(string, string), float> _byContractAndSeniority;
    private readonly Dictionary<string, float> _byContract;
    private readonly float _overall;

    public static IReadOnlyList<float> Predict(IReadOnlyList<SalaryInput> train, IReadOnlyList<SalaryInput> rows)
    {
        var baseline = new MedianBaseline(train);

        return rows.Select(baseline.Predict).ToList();
    }
    
    private MedianBaseline(IReadOnlyList<SalaryInput> train)
    {
        _byContractAndSeniority = train
            .GroupBy(r => (r.ContractType, r.Seniority))
            .ToDictionary(g => g.Key, g => Median(g.Select(r => r.Label)));
        _byContract = train
            .GroupBy(r => r.ContractType)
            .ToDictionary(g => g.Key, g => Median(g.Select(r => r.Label)));
        _overall = Median(train.Select(r => r.Label));
    }

    private float Predict(SalaryInput row)
    {
        if (_byContractAndSeniority.TryGetValue((row.ContractType, row.Seniority), out var median))
        {
            return median;
        }

        return _byContract.TryGetValue(row.ContractType, out median) ? median : _overall;
    }

    private static float Median(IEnumerable<float> values)
    {
        var sorted = values.Order().ToList();
        var middle = sorted.Count / 2;

        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}