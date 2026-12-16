import { useEffect, useMemo, useState, type ReactNode } from 'react';
import { getMe } from '../api/get-me';
import { login as loginRequest } from '../api/login';
import { logout as logoutRequest } from '../api/logout';
import { register as registerRequest } from '../api/register';
import type { AuthState, LoginData, RegisterData, User } from '../types';
import { AuthContext } from './auth-context';

type AuthProviderProps = {
    children: ReactNode;
};

export function AuthProvider({ children }: AuthProviderProps) {
    const [user, setUser] = useState<User | null>(null);
    const [status, setStatus] = useState<AuthState['status']>('loading');

    useEffect(() => {
        let cancelled = false;

        getMe()
            .catch(() => null)
            .then((me) => {
                if (cancelled) return;
                setUser(me);
                setStatus('ready');
            });

        return () => {
            cancelled = true;
        };
    }, []);

    const auth = useMemo<AuthState>(
        () => ({
            user,
            status,
            login: async (data: LoginData) => setUser(await loginRequest(data)),
            register: async (data: RegisterData) => setUser(await registerRequest(data)),
            logout: async () => {
                try {
                    await logoutRequest();
                } finally {
                    setUser(null);
                }
            },
        }),
        [user, status],
    );

    return <AuthContext value={auth}>{children}</AuthContext>;
}
