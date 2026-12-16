import { apiDelete, apiGet, apiPut } from '@/lib/api-client';
import type { OfferListItem } from '../types';

export function getFavorites(): Promise<OfferListItem[]> {
    return apiGet<OfferListItem[]>('favorites');
}

export function getFavoriteIds(): Promise<number[]> {
    return apiGet<number[]>('favorites/ids');
}

export function addFavorite(offerId: number): Promise<void> {
    return apiPut<void>(`favorites/${offerId}`);
}

export function removeFavorite(offerId: number): Promise<void> {
    return apiDelete<void>(`favorites/${offerId}`);
}
