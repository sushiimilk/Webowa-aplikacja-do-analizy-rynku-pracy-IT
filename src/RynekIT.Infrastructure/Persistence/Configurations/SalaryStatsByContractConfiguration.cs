using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RynekIT.Domain.Offers;

namespace RynekIT.Infrastructure.Persistence.Configurations;

internal sealed class SalaryStatsByContractConfiguration : IEntityTypeConfiguration<SalaryStatsByContract>
{
    public void Configure(EntityTypeBuilder<SalaryStatsByContract> builder)
    {
        builder.HasNoKey();
        builder.ToView("vw_SalaryStatsByContract", "dbo");

        builder.Property(x => x.EmploymentType).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.LowerQuartileSalary).HasPrecision(12, 0);
        builder.Property(x => x.MedianSalary).HasPrecision(12, 0);
        builder.Property(x => x.UpperQuartileSalary).HasPrecision(12, 0);
        builder.Property(x => x.SalaryCurrency).HasMaxLength(3).IsFixedLength();
    }
}
