import { apiGet } from '@/lib/api-client';
import type { ContractSalaryStats } from '../types';

export function getSalaryStatsByContract(): Promise<ContractSalaryStats[]> {
    return apiGet<ContractSalaryStats[]>('analytics/salaries/contracts');
}
