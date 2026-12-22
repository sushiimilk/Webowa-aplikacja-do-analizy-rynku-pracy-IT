import { SourceLink } from '@/components/ui/SourceLink';
import { offerSourceLabel } from '@/lib/offer-sources';
import type { OfferListItem } from '../types';
import { employmentTypeLabels, formatSalaryAmount, sortSalaries } from '../utils/salary';
import { workModeLabels } from '../utils/work-mode';
import { FavoriteButton } from './FavoriteButton';

function OfferSalaries({ offer }: { offer: OfferListItem }) {
    if (offer.salaries.length === 0) {
        return <p className="offer-card__salary offer-card__salary--missing">Wynagrodzenie nie podane</p>;
    }

    return (
        <ul className="offer-card__salaries">
            {sortSalaries(offer.salaries).map((salary) => {
                const amount = formatSalaryAmount(salary);

                return (
                    <li key={salary.employmentType ?? 'unknown'} className="offer-card__salary">
                        {salary.employmentType && (
                            <span className="contract-badge">{employmentTypeLabels[salary.employmentType]}</span>
                        )}
                        {amount ?? <span className="offer-card__salary--missing">wynagrodzenie nie podane</span>}
                    </li>
                );
            })}
        </ul>
    );
}

type OfferCardProps = {
    offer: OfferListItem;
    isFavorite?: boolean;
    onToggleFavorite?: () => void;
};

export function OfferCard({ offer, isFavorite = false, onToggleFavorite }: OfferCardProps) {
    const details = [offer.company, offer.location, offer.workMode && workModeLabels[offer.workMode]]
        .filter(Boolean)
        .join(' · ');

    return (
        <article className="offer-card">
            <div className="offer-card__header">
                <a className="offer-card__title" href={offer.sourceUrl} target="_blank" rel="noreferrer">
                    {offer.title}
                </a>
                {onToggleFavorite && <FavoriteButton isFavorite={isFavorite} onToggle={onToggleFavorite} />}
            </div>
            <p className="offer-card__details">{details}</p>
            <OfferSalaries offer={offer} />
            <p className="offer-card__source">
                <SourceLink label={offerSourceLabel(offer.source)} url={offer.sourceUrl} />
            </p>
        </article>
    );
}
