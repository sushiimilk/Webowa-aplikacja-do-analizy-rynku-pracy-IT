import { useContext } from 'react';
import { AuthContext } from '../components/auth-context';
import type { AuthState } from '../types';

export function useAuth(): AuthState {
    const auth = useContext(AuthContext);

    if (!auth) {
        throw new Error('useAuth musi być użyty wewnątrz <AuthProvider>');
    }

    return auth;
}
