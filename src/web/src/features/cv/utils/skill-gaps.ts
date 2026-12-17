import type { CvOfferMatch } from '../types';

export type SkillGap = {
    skill: string;
    offerCount: number;
};

export function getSkillGaps(matches: CvOfferMatch[], limit = 8): SkillGap[] {
    const counts = new Map<string, number>();

    for (const match of matches) {
        for (const skill of match.missingSkills) {
            counts.set(skill, (counts.get(skill) ?? 0) + 1);
        }
    }

    return [...counts]
        .map(([skill, offerCount]) => ({ skill, offerCount }))
        .sort((a, b) => b.offerCount - a.offerCount || a.skill.localeCompare(b.skill))
        .slice(0, limit);
}
