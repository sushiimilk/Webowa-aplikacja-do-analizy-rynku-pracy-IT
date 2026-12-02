import { apiPost } from '@/lib/api-client';
import type { CvAnalysis } from '../types';

export function analyzeCv(file: File): Promise<CvAnalysis> {
    const body = new FormData();
    body.append('file', file);

    return apiPost<CvAnalysis>('cv/analyze', body);
}
