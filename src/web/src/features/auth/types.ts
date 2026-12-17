export type User = {
    email: string;
};

export type LoginData = {
    email: string;
    password: string;
    rememberMe: boolean;
};

export type RegisterData = {
    email: string;
    password: string;
};

export type AuthState = {
    user: User | null;
    status: 'loading' | 'ready';
    login: (data: LoginData) => Promise<void>;
    register: (data: RegisterData) => Promise<void>;
    logout: () => Promise<void>;
};
