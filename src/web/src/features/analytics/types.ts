export type MarketSummary = {
    offerCount: number;
    remoteShare: number;
    medianSalary: number | null;  
    salaryCurrency: string;
};

export type SkillDemand = {
    skill: string;
    offerCount: number;
    share: number;               
};

export type ContractType = 'Permanent' | 'B2B';

export type ContractSalaryStats = {
    employmentType: ContractType;
    offerCount: number;
    lowerQuartileSalary: number | null;
    medianSalary: number | null;
    upperQuartileSalary: number | null;
    salaryCurrency: string;
};
