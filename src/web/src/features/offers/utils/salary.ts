import { formatNumber } from '@/lib/format';
import type { EmploymentType, OfferSalary, SalaryPeriod } from '../types';

export const employmentTypeLabels: Record<EmploymentType, string> = {
    Permanent: 'UoP',
    B2B: 'B2B',
    Mandate: 'Zlecenie',
    Internship: 'Staż',
};

const employmentTypeOrder: EmploymentType[] = ['Permanent', 'B2B', 'Mandate', 'Internship'];

const salaryPeriodLabels: Record<SalaryPeriod, string> = {
    Hour: 'godz.',
    Month: 'mies.',
    Year: 'rok',
};

function orderOf(salary: OfferSalary): number {
    return salary.employmentType === null ? employmentTypeOrder.length : employmentTypeOrder.indexOf(salary.employmentType);
}

export function sortSalaries(salaries: OfferSalary[]): OfferSalary[] {
    return [...salaries].sort((a, b) => orderOf(a) - orderOf(b));
}

export function formatSalaryAmount(salary: OfferSalary): string | null {
    const { salaryMin: min, salaryMax: max } = salary;
    if (min === null && max === null) return null;

    const range =
        min === null ? `do ${formatNumber(max!)}` : max === null || max === min ? `od ${formatNumber(min)}` : `${formatNumber(min)} – ${formatNumber(max)}`;
    const currency = salary.salaryCurrency ? ` ${salary.salaryCurrency}` : '';
    const period = salary.salaryPeriod ? ` / ${salaryPeriodLabels[salary.salaryPeriod]}` : '';

    return `${range}${currency}${period}`;
}
