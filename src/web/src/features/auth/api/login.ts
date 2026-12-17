import { apiPost } from '@/lib/api-client';
import type { LoginData, User } from '../types';

export function login(data: LoginData): Promise<User> {
    return apiPost<User>('auth/login', data);
}
