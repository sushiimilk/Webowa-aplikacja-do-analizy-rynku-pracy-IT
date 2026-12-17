import { ApiError, apiGet } from '@/lib/api-client';
import type { User } from '../types';

export async function getMe(): Promise<User | null> {
    try {
        return await apiGet<User>('auth/me');
    } catch (error) {
        if (error instanceof ApiError && error.status === 401) return null;
        throw error;
    }
}
