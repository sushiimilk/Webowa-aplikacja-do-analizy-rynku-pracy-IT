export class ApiError extends Error {
    readonly status: number;
    readonly detail: string | null;

    constructor(path: string, status: number, detail: string | null = null) {
        super(`API ${path}: ${status}`);
        this.status = status;
        this.detail = detail;
    }
}

async function readProblemDetail(response: Response): Promise<string | null> {
    try {
        const problem = (await response.json()) as { detail?: unknown };
        return typeof problem.detail === 'string' ? problem.detail : null;
    } catch {
        return null;
    }
}

async function send<T>(path: string, url: string, init?: RequestInit): Promise<T> {
    const response = await fetch(url, init);

    if (!response.ok) {
        throw new ApiError(path, response.status, await readProblemDetail(response));
    }

    return (await response.json()) as T;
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

export function apiPost<T>(path: string, body: FormData): Promise<T> {
    return send<T>(path, `/api/${path}`, { method: 'POST', body });
}
