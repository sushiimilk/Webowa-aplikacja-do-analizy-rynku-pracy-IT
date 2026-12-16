import { SourceLink } from '@/components/ui/SourceLink';
import { formatNumber } from '@/lib/format';
import { offerSourceLabel } from '@/lib/offer-sources';
import type { OfferListItem } from '../types';
import { workModeLabels } from '../utils/work-mode';
import { FavoriteButton } from './FavoriteButton';

function formatSalary(offer: OfferListItem): string {
    if (offer.salaryMin === null && offer.salaryMax === null) return 'Wynagrodzenie nie podane';

    const min = offer.salaryMin === null ? '?' : formatNumber(offer.salaryMin);
    const max = offer.salaryMax === null ? '?' : formatNumber(offer.salaryMax);

    return `${min} – ${max} ${offer.salaryCurrency ?? ''}`.trim();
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
            <p className="offer-card__salary">{formatSalary(offer)}</p>
            <p className="offer-card__source">
                <SourceLink label={offerSourceLabel(offer.source)} url={offer.sourceUrl} />
            </p>
        </article>
    );
}
