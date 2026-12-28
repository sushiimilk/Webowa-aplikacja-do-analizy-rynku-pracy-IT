import type { EmploymentType, OfferSalary } from '@/lib/salary';

export type WorkMode = 'Remote' | 'Hybrid' | 'Onsite';

export type OfferListItem = {
    id: number;
    title: string;
    company: string;
    location: string | null;
    workMode: WorkMode | null;
    salaries: OfferSalary[];
    source: string;
    sourceUrl: string;
    publishedAt: string | null;
};

export type OfferFilters = {
    phrase: string;
    workMode: WorkMode | null;
    employmentType: EmploymentType | null;
    withSalary: boolean;
};

export type PagedResult<T> = {
    items: T[];
    page: number;
    pageSize: number;
    totalCount: number;
    totalPages: number;
};
