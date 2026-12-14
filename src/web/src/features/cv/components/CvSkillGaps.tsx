import { capitalize } from '@/lib/format';
import type { SkillGap } from '../utils/skill-gaps';

type CvSkillGapsProps = {
    gaps: SkillGap[];
    offerCount: number;
};

function offersLabel(count: number): string {
    if (count === 1) return 'oferta';
    const lastDigit = count % 10;
    const lastTwoDigits = count % 100;
    if (lastDigit >= 2 && lastDigit <= 4 && (lastTwoDigits < 12 || lastTwoDigits > 14)) return 'oferty';
    return 'ofert';
}

export function CvSkillGaps({ gaps, offerCount }: CvSkillGapsProps) {
    return (
        <section className="cv-gaps">
            <h2>Czego warto się nauczyć</h2>
            <p className="cv-gaps__intro">
                Technologie, których brakuje w CV, a które najczęściej wymagają dopasowane oferty (
                {offerCount} {offersLabel(offerCount)}).
            </p>
            <ol className="cv-gaps__list">
                {gaps.map((gap) => (
                    <li key={gap.skill} className="cv-gaps__item">
                        <span className="cv-gaps__name">{capitalize(gap.skill)}</span>
                        <span className="cv-gaps__track">
                            <span className="cv-gaps__bar" style={{ width: `${(gap.offerCount / offerCount) * 100}%` }} />
                        </span>
                        <span className="cv-gaps__count">
                            {gap.offerCount} z {offerCount}
                        </span>
                    </li>
                ))}
            </ol>
        </section>
    );
}
