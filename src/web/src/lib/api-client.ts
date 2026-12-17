export type ValidationErrors = Record<string, string[]>;

export class ApiError extends Error {
    readonly status: number;
    readonly detail: string | null;
    readonly errors: ValidationErrors | null;

    constructor(path: string, status: number, detail: string | null = null, errors: ValidationErrors | null = null) {
        super(`API ${path}: ${status}`);
        this.status = status;
        this.detail = detail;
        this.errors = errors;
    }

    get messages(): string[] {
        const fromErrors = Object.values(this.errors ?? {}).flat();
        if (fromErrors.length > 0) return fromErrors;
        return this.detail ? [this.detail] : [];
    }
}

type Problem = {
    detail: string | null;
    errors: ValidationErrors | null;
};

function isValidationErrors(value: unknown): value is ValidationErrors {
    return (
        typeof value === 'object' &&
        value !== null &&
        Object.values(value).every((messages) => Array.isArray(messages) && messages.every((m) => typeof m === 'string'))
    );
}

async function readProblem(response: Response): Promise<Problem> {
    try {
        const problem = (await response.json()) as { detail?: unknown; errors?: unknown };
        return {
            detail: typeof problem.detail === 'string' ? problem.detail : null,
            errors: isValidationErrors(problem.errors) ? problem.errors : null,
        };
    } catch {
        return { detail: null, errors: null };
    }
}

async function send<T>(path: string, url: string, init?: RequestInit): Promise<T> {
    const response = await fetch(url, init);

    if (!response.ok) {
        const problem = await readProblem(response);
        throw new ApiError(path, response.status, problem.detail, problem.errors);
    }

    const text = await response.text();
    return (text ? JSON.parse(text) : undefined) as T;
}

export function apiGet<T>(path: string, params?: Record<string, string | number | undefined>): Promise<T> {
    const query = new URLSearchParams();

    for (const [key, value] of Object.entries(params ?? {})) {
        if (value !== undefined && value !== '') {
            query.append(key, String(value));
        }
    }

    const queryString = query.toString();
    return send<T>(path, `/api/${path}${queryString ? `?${queryString}` : ''}`);
}

export function apiPut<T>(path: string): Promise<T> {
    return send<T>(path, `/api/${path}`, { method: 'PUT' });
}

export function apiDelete<T>(path: string): Promise<T> {
    return send<T>(path, `/api/${path}`, { method: 'DELETE' });
}

export function apiPost<T>(path: string, body?: FormData | object): Promise<T> {
    if (body === undefined || body instanceof FormData) {
        return send<T>(path, `/api/${path}`, { method: 'POST', body });
    }

    return send<T>(path, `/api/${path}`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
    });
}
