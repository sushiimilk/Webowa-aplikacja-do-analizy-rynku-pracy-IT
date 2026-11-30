import { apiGet } from '@/lib/api-client';
import type { MarketSummary } from '../types';

export function getMarketSummary(): Promise<MarketSummary> {
    return apiGet<MarketSummary>('analytics/summary');
}
