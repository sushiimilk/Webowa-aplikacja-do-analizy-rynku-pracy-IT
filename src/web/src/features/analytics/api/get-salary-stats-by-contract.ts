import { apiGet } from '@/lib/api-client';
import type { ContractSalaryStats } from '../types';

export function getSalaryStatsByContract(skill: string): Promise<ContractSalaryStats[]> {
    return apiGet<ContractSalaryStats[]>('analytics/salaries/contracts', { skill });
}
