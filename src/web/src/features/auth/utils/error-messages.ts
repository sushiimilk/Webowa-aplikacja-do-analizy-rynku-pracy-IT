import { ApiError } from '@/lib/api-client';

export function errorMessages(error: unknown, fallback: string): string[] {
    if (error instanceof ApiError && error.messages.length > 0) return error.messages;
    return [fallback];
}
