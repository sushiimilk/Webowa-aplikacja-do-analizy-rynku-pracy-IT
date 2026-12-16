export const returnParam = 'powrot';

export function parseReturnPath(value: string | null): string {
    if (!value || !value.startsWith('/') || value.startsWith('//')) return '/';
    return value;
}

export function withReturnPath(page: string, returnPath: string): string {
    if (returnPath === '/') return page;
    return `${page}?${returnParam}=${encodeURIComponent(returnPath)}`;
}
