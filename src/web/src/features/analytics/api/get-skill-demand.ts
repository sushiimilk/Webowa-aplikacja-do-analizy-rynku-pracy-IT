import { apiGet } from '@/lib/api-client';
import type { SkillDemand } from '../types';

export function getSkillDemand(top: number): Promise<SkillDemand[]> {
    return apiGet<SkillDemand[]>('analytics/skills', { top });
}
