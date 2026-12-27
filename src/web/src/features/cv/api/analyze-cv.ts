import { apiPost } from '@/lib/api-client';
import type { CvAnalysis, CvLevel } from '../types';

export function analyzeCv(file: File, level: CvLevel | null): Promise<CvAnalysis> {
    const body = new FormData();
    body.append('file', file);
    if (level) body.append('level', level);

    return apiPost<CvAnalysis>('cv/analyze', body);
}
