import type { OfferSalary } from '@/lib/salary';

export type Seniority = 'Intern' | 'Junior' | 'Mid' | 'Senior' | 'Lead';

export type CvLevel = Extract<Seniority, 'Junior' | 'Mid' | 'Senior'>;

export type CvOfferMatch = {
    offerId: number;
    title: string;
    company: string;
    source: string;
    sourceUrl: string;
    seniority: Seniority | null;
    salaries: OfferSalary[];
    matchPercent: number;     // 0-100
    matchedSkills: string[];  // umiejetnosci z CV, ktorych oferta wymaga
    missingSkills: string[];  // wymagane przez oferte, a brakujace w CV
};

export type CvAnalysis = {
    skills: string[];         // umiejetnosci rozpoznane w CV
    hasEnoughSkills: boolean;
    matches: CvOfferMatch[];  // najlepiej dopasowane oferty, od najlepszej
};
