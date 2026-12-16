import { apiPost } from '@/lib/api-client';
import type { RegisterData, User } from '../types';

export function register(data: RegisterData): Promise<User> {
    return apiPost<User>('auth/register', data);
}
