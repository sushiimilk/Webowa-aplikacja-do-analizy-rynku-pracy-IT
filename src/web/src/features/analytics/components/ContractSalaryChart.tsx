import { formatMoney, formatNumber } from '@/lib/format';
import type { ContractSalaryStats, ContractType } from '../types';

const contractLabels: Record<ContractType, string> = {
    Permanent: 'Umowa o pracę',
    B2B: 'B2B',
};

const smallSampleLimit = 20;

type ContractSalaryChartProps = {
    stats: ContractSalaryStats[];
};

function offerCountLabel(count: number): string {
    const lastDigit = count % 10;
    const lastTwoDigits = count % 100;
    if (count === 1) return 'oferta';
    if (lastDigit >= 2 && lastDigit <= 4 && (lastTwoDigits < 12 || lastTwoDigits > 14)) return 'oferty';
    return 'ofert';
}

function toPercent(value: number, max: number): string {
    return `${(value / max) * 100}%`;
}

export function ContractSalaryChart({ stats }: ContractSalaryChartProps) {
    const max = Math.max(...stats.map((s) => s.upperQuartileSalary ?? s.medianSalary ?? 0)) * 1.15;

    return (
        <ul className="contract-salaries">
            {stats.map((s) => (
                <li key={s.employmentType} className="contract-salary">
                    <div className="contract-salary__header">
                        <span className="contract-salary__name">{contractLabels[s.employmentType]}</span>
                        <span className="contract-salary__count">{formatNumber(s.offerCount)} {offerCountLabel(s.offerCount)}</span>
                    </div>

                    {s.medianSalary === null ? (
                        <span className="contract-salary__empty">Brak ofert z podanym wynagrodzeniem</span>
                    ) : (
                        <>
                            <span className="contract-salary__median">
                                {formatMoney(s.medianSalary, s.salaryCurrency)}
                                <span className="contract-salary__median-label"> mediana</span>
                            </span>

                            <span className="contract-salary__track" aria-hidden="true">
                                {s.lowerQuartileSalary !== null && s.upperQuartileSalary !== null && (
                                    <span
                                        className="contract-salary__range"
                                        style={{
                                            left: toPercent(s.lowerQuartileSalary, max),
                                            width: toPercent(s.upperQuartileSalary - s.lowerQuartileSalary, max),
                                        }}
                                    />
                                )}
                                <span className="contract-salary__marker" style={{ left: toPercent(s.medianSalary, max) }} />
                            </span>

                            {s.lowerQuartileSalary !== null && s.upperQuartileSalary !== null && (
                                <span className="contract-salary__range-label">
                                    Połowa ofert: {formatMoney(s.lowerQuartileSalary, s.salaryCurrency)} –{' '}
                                    {formatMoney(s.upperQuartileSalary, s.salaryCurrency)}
                                </span>
                            )}

                            {s.offerCount < smallSampleLimit && (
                                <span className="contract-salary__warning">Mało danych, traktuj kwoty orientacyjnie</span>
                            )}
                        </>
                    )}
                </li>
            ))}
        </ul>
    );
}
