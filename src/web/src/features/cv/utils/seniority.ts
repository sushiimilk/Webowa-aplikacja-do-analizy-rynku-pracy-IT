import type { CvLevel, Seniority } from '../types';

export const seniorityLabels: Record<Seniority, string> = {
    Intern: 'Staż',
    Junior: 'Junior',
    Mid: 'Mid',
    Senior: 'Senior',
    Lead: 'Lead',
};

export const cvLevels: CvLevel[] = ['Junior', 'Mid', 'Senior'];

export function parseCvLevel(value: string): CvLevel | null {
    return cvLevels.find((level) => level === value) ?? null;
}
