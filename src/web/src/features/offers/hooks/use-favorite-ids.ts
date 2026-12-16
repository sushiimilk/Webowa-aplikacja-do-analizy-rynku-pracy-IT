import { useState } from 'react';
import { useAuth } from '@/features/auth/hooks/use-auth';
import { useAsync } from '@/lib/use-async';
import { addFavorite, getFavoriteIds, removeFavorite } from '../api/favorites';

type FavoriteChanges = {
    owner: string | null;
    values: Record<number, boolean>;
};

export type FavoriteIds = {
    enabled: boolean;
    isFavorite: (offerId: number) => boolean;
    toggle: (offerId: number) => Promise<void>;
};

export function useFavoriteIds(): FavoriteIds {
    const { user } = useAuth();
    const owner = user?.email ?? null;

    const loaded = useAsync(() => (owner ? getFavoriteIds() : Promise.resolve([])), [owner]);
    const [changes, setChanges] = useState<FavoriteChanges>({ owner: null, values: {} });

    const values = changes.owner === owner ? changes.values : {};
    const loadedIds = loaded.status === 'success' ? loaded.data : [];

    function isFavorite(offerId: number): boolean {
        return values[offerId] ?? loadedIds.includes(offerId);
    }

    function setFavorite(offerId: number, value: boolean) {
        setChanges((current) => ({
            owner,
            values: { ...(current.owner === owner ? current.values : {}), [offerId]: value },
        }));
    }

    async function toggle(offerId: number) {
        const next = !isFavorite(offerId);
        setFavorite(offerId, next);
        try {
            await (next ? addFavorite(offerId) : removeFavorite(offerId));
        } catch {
            setFavorite(offerId, !next);
        }
    }

    return { enabled: owner !== null, isFavorite, toggle };
}
