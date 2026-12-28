import { SalaryList } from '@/components/ui/SalaryList';
import { SourceLink } from '@/components/ui/SourceLink';
import { StatusMessage } from '@/components/ui/StatusMessage';
import { offerSourceLabel } from '@/lib/offer-sources';
import type { CvAnalysis, CvOfferMatch } from '../types';
import { seniorityLabels } from '../utils/seniority';
import { getSkillGaps } from '../utils/skill-gaps';
import { CvSkillGaps } from './CvSkillGaps';
import { SkillTag } from './SkillTag';

function MatchCard({ match }: { match: CvOfferMatch }) {
    return (
        <article className="cv-match">
            <div className="cv-match__header">
                <a className="cv-match__title" href={match.sourceUrl} target="_blank" rel="noreferrer">
                    {match.title}
                </a>
                <span className="cv-match__percent">{match.matchPercent}%</span>
            </div>
            <p className="cv-match__company">
                {match.company} · {match.seniority && `${seniorityLabels[match.seniority]} · `}
                <SourceLink label={offerSourceLabel(match.source)} url={match.sourceUrl} />
            </p>

            <div className="cv-match__salaries">
                <SalaryList salaries={match.salaries} />
            </div>

            <div className="cv-match__track">
                <span className="cv-match__bar" style={{ width: `${match.matchPercent}%` }} />
            </div>

            <div className="skill-tags">
                {match.matchedSkills.map((skill) => (
                    <SkillTag key={skill} name={skill} variant="matched" />
                ))}
                {match.missingSkills.map((skill) => (
                    <SkillTag key={skill} name={skill} variant="missing" />
                ))}
            </div>
        </article>
    );
}

type CvAnalysisResultProps = {
    analysis: CvAnalysis;
};

export function CvAnalysisResult({ analysis }: CvAnalysisResultProps) {
    const gaps = getSkillGaps(analysis.matches);

    return (
        <div className="cv-result">
            <h2>Rozpoznane umiejętności</h2>
            {analysis.skills.length === 0 ? (
                <StatusMessage>Nie rozpoznano żadnych umiejętności w CV.</StatusMessage>
            ) : (
                <div className="skill-tags">
                    {analysis.skills.map((skill) => (
                        <SkillTag key={skill} name={skill} />
                    ))}
                </div>
            )}

            {gaps.length > 0 && <CvSkillGaps gaps={gaps} offerCount={analysis.matches.length} />}

            <h2>Najlepiej dopasowane oferty</h2>
            {!analysis.hasEnoughSkills && (
                <StatusMessage>
                    Za mało danych w CV. Oferty dobieramy od dwóch wspólnych technologii, więc dopisz do CV
                    narzędzia i technologie, które znasz.
                </StatusMessage>
            )}
            {analysis.hasEnoughSkills && analysis.matches.length === 0 && (
                <StatusMessage>
                    Żadna oferta nie ma co najmniej dwóch technologii wspólnych z CV. Spróbuj też poziomu „Dowolny”.
                </StatusMessage>
            )}
            {analysis.matches.length > 0 && (
                <>
                    <p className="cv-result__legend">
                        <SkillTag name="masz" variant="matched" /> <SkillTag name="brakuje" variant="missing" />
                    </p>
                    <div className="cv-matches">
                        {analysis.matches.map((match) => (
                            <MatchCard key={match.offerId} match={match} />
                        ))}
                    </div>
                </>
            )}
        </div>
    );
}
