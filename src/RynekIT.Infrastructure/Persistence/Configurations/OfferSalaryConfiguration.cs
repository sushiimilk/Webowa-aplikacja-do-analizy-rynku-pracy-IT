using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RynekIT.Domain.Offers;

namespace RynekIT.Infrastructure.Persistence.Configurations;

internal sealed class OfferSalaryConfiguration : IEntityTypeConfiguration<OfferSalary>
{
    public void Configure(EntityTypeBuilder<OfferSalary> builder)
    {
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_OfferSalaries_SalaryRange",
                "[SalaryMin] IS NULL OR [SalaryMax] IS NULL OR [SalaryMin] <= [SalaryMax]");
            t.HasCheckConstraint("CK_OfferSalaries_SalaryNormalizedRange",
                "[SalaryMinNormalized] IS NULL OR [SalaryMaxNormalized] IS NULL OR [SalaryMinNormalized] <= [SalaryMaxNormalized]");
            t.HasCheckConstraint("CK_OfferSalaries_EstimateOnlyWhenHidden",
                "[SalaryEstimateNormalized] IS NULL OR ([SalaryMin] IS NULL AND [SalaryMax] IS NULL)");
        });

        builder.Property(x => x.EmploymentType).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.SalaryPeriod).HasConversion<string>().HasMaxLength(10);
        builder.Property(x => x.SalaryCurrency).HasMaxLength(3).IsFixedLength();
        builder.Property(x => x.SalaryMin).HasPrecision(12, 2);
        builder.Property(x => x.SalaryMax).HasPrecision(12, 2);
        builder.Property(x => x.SalaryMinNormalized).HasPrecision(12, 2);
        builder.Property(x => x.SalaryMaxNormalized).HasPrecision(12, 2);
        builder.Property(x => x.SalaryEstimateNormalized).HasPrecision(12, 2);

        builder.HasIndex(x => new { x.OfferId, x.EmploymentType }).IsUnique();

        builder.HasOne(x => x.Offer)
            .WithMany(o => o.Salaries)
            .HasForeignKey(x => x.OfferId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
