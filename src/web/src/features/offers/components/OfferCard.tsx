import { SalaryList } from '@/components/ui/SalaryList';
import { SourceLink } from '@/components/ui/SourceLink';
import { offerSourceLabel } from '@/lib/offer-sources';
import type { OfferListItem } from '../types';
import { isNewOffer } from '../utils/new-offer';
import { workModeLabels } from '../utils/work-mode';
import { FavoriteButton } from './FavoriteButton';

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
                {isNewOffer(offer.publishedAt) && <span className="offer-card__new">Nowa</span>}
                {onToggleFavorite && <FavoriteButton isFavorite={isFavorite} onToggle={onToggleFavorite} />}
            </div>
            <p className="offer-card__details">{details}</p>
            <SalaryList salaries={offer.salaries} />
            <p className="offer-card__source">
                <SourceLink label={offerSourceLabel(offer.source)} url={offer.sourceUrl} />
            </p>
        </article>
    );
}
