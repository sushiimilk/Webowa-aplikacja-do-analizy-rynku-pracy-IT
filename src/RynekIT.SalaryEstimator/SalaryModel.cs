using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

namespace RynekIT.SalaryEstimator;

public static class SalaryModel
{
    private static readonly string[] Categories =
    [
        nameof(SalaryInput.ContractType),
        nameof(SalaryInput.Seniority),
        nameof(SalaryInput.City),
        nameof(SalaryInput.WorkMode),
        nameof(SalaryInput.Source),
    ];

    public static IReadOnlyList<float> Predict(IReadOnlyList<SalaryInput> train, IReadOnlyList<SalaryInput> rows)
    {
        // stały seed i jeden wątek - te same dane dają zawsze ten sam wynik
        var ml = new MLContext(seed: 42);

        var pipeline = ml.Transforms.Text.FeaturizeText(nameof(SalaryInput.Title))
            .Append(ml.Transforms.Text.FeaturizeText(nameof(SalaryInput.Tags)))
            .Append(ml.Transforms.Categorical.OneHotEncoding(
                Categories.Select(c => new InputOutputColumnPair(c)).ToArray()))
            .Append(ml.Transforms.Concatenate(
                "Features", [nameof(SalaryInput.Title), nameof(SalaryInput.Tags), .. Categories]))
            .Append(ml.Transforms.Expression("LogSalary", "x => log(x)", nameof(SalaryInput.Label)))
            .Append(ml.Regression.Trainers.Sdca(new SdcaRegressionTrainer.Options
            {
                LabelColumnName = "LogSalary",
                NumberOfThreads = 1,
            }));

        var model = pipeline.Fit(ml.Data.LoadFromEnumerable(train));

        return model.Transform(ml.Data.LoadFromEnumerable(rows))
            .GetColumn<float>("Score")
            .Select(MathF.Exp)
            .ToList();
    }
}