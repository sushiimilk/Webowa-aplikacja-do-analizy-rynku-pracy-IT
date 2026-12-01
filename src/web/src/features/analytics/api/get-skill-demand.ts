import { apiGet } from '@/lib/api-client';
import type { SkillDemand } from '../types';

export function getSkillDemand(): Promise<SkillDemand[]> {
    return apiGet<SkillDemand[]>('analytics/skills');
}
