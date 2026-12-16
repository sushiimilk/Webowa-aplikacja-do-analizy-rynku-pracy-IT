import { useState } from 'react';
import { Link } from 'react-router';
import { StatusMessage } from '@/components/ui/StatusMessage';
import { useAuth } from '@/features/auth/hooks/use-auth';
import { useAsync } from '@/lib/use-async';
import { getFavorites, removeFavorite } from '../api/favorites';
import { OfferCard } from './OfferCard';
import './offers.css';

function FavoritesList({ owner }: { owner: string }) {
    const favorites = useAsync(getFavorites, [owner]);
    const [removedIds, setRemovedIds] = useState<number[]>([]);
    const [removeFailed, setRemoveFailed] = useState(false);

    if (favorites.status === 'loading') return <StatusMessage>Ładowanie ulubionych...</StatusMessage>;
    if (favorites.status === 'error') return <StatusMessage variant="error">Nie udało się pobrać ulubionych.</StatusMessage>;

    const visible = favorites.data.filter((offer) => !removedIds.includes(offer.id));

    async function handleRemove(offerId: number) {
        setRemoveFailed(false);
        setRemovedIds((ids) => [...ids, offerId]);
        try {
            await removeFavorite(offerId);
        } catch {
            setRemovedIds((ids) => ids.filter((id) => id !== offerId));
            setRemoveFailed(true);
        }
    }

    return (
        <>
            {removeFailed && <StatusMessage variant="error">Nie udało się usunąć oferty z ulubionych.</StatusMessage>}

            {visible.length === 0 ? (
                <StatusMessage>
                    Nie masz jeszcze ulubionych ofert. Kliknij ☆ przy ofercie na <Link to="/">liście ofert</Link>.
                </StatusMessage>
            ) : (
                <div className="offers-grid">
                    {visible.map((offer) => (
                        <OfferCard key={offer.id} offer={offer} isFavorite onToggleFavorite={() => void handleRemove(offer.id)} />
                    ))}
                </div>
            )}
        </>
    );
}

export function FavoritesPage() {
    const { user, status } = useAuth();

    return (
        <section>
            <h1>Ulubione oferty</h1>

            {status === 'loading' && <StatusMessage>Ładowanie...</StatusMessage>}
            {status === 'ready' && !user && (
                <StatusMessage>
                    <Link to={`/logowanie?powrot=${encodeURIComponent('/ulubione')}`}>Zaloguj się</Link>, żeby zapisywać
                    oferty w ulubionych.
                </StatusMessage>
            )}
            {user && <FavoritesList owner={user.email} />}
        </section>
    );
}
