export type WorkMode = 'Remote' | 'Hybrid' | 'Onsite';

export type EmploymentType = 'Permanent' | 'B2B' | 'Mandate' | 'Internship';

export type SalaryPeriod = 'Hour' | 'Month' | 'Year';

export type OfferSalary = {
    employmentType: EmploymentType | null;
    salaryMin: number | null;
    salaryMax: number | null;
    salaryCurrency: string | null;
    salaryPeriod: SalaryPeriod | null;
};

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
};

export type PagedResult<T> = {
    items: T[];
    page: number;
    pageSize: number;
    totalCount: number;
    totalPages: number;
};
