import { employmentTypeLabels, formatSalaryAmount, sortSalaries, type OfferSalary } from '@/lib/salary';
import './ui.css';

type SalaryListProps = {
    salaries: OfferSalary[];
};

export function SalaryList({ salaries }: SalaryListProps) {
    if (salaries.length === 0) {
        return <p className="salary-list__item salary-list__item--missing">Wynagrodzenie nie podane</p>;
    }

    return (
        <ul className="salary-list">
            {sortSalaries(salaries).map((salary) => {
                const amount = formatSalaryAmount(salary);

                return (
                    <li key={salary.employmentType ?? 'unknown'} className="salary-list__item">
                        {salary.employmentType && (
                            <span className="contract-badge">{employmentTypeLabels[salary.employmentType]}</span>
                        )}
                        {amount ?? <span className="salary-list__item--missing">wynagrodzenie nie podane</span>}
                    </li>
                );
            })}
        </ul>
    );
}
