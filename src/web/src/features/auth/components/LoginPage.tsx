import { useState, type FormEvent } from 'react';
import { Link, Navigate, useSearchParams } from 'react-router';
import { useAuth } from '../hooks/use-auth';
import { errorMessages } from '../utils/error-messages';
import { parseReturnPath, returnParam, withReturnPath } from '../utils/return-path';
import { FormErrors } from './FormErrors';
import './auth.css';

export function LoginPage() {
    const { user, login } = useAuth();
    const [searchParams] = useSearchParams();
    const returnPath = parseReturnPath(searchParams.get(returnParam));

    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');
    const [rememberMe, setRememberMe] = useState(false);
    const [errors, setErrors] = useState<string[]>([]);
    const [isSubmitting, setIsSubmitting] = useState(false);

    if (user) return <Navigate to={returnPath} replace />;

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setErrors([]);
        setIsSubmitting(true);
        try {
            await login({ email: email.trim(), password, rememberMe });
        } catch (error) {
            setErrors(errorMessages(error, 'Nie udało się zalogować. Spróbuj ponownie.'));
        } finally {
            setIsSubmitting(false);
        }
    }

    return (
        <section className="auth-page">
            <h1>Logowanie</h1>

            <form className="auth-form" onSubmit={handleSubmit}>
                <label className="auth-form__field">
                    <span>E-mail</span>
                    <input
                        type="email"
                        autoComplete="email"
                        required
                        value={email}
                        onChange={(e) => setEmail(e.target.value)}
                    />
                </label>

                <label className="auth-form__field">
                    <span>Hasło</span>
                    <input
                        type="password"
                        autoComplete="current-password"
                        required
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                    />
                </label>

                <label className="auth-form__checkbox">
                    <input type="checkbox" checked={rememberMe} onChange={(e) => setRememberMe(e.target.checked)} />
                    <span>Zapamiętaj mnie</span>
                </label>

                <FormErrors messages={errors} />

                <button type="submit" className="button button--primary" disabled={isSubmitting}>
                    {isSubmitting ? 'Logowanie...' : 'Zaloguj się'}
                </button>
            </form>

            <p className="auth-page__switch">
                Nie masz konta? <Link to={withReturnPath('/rejestracja', returnPath)}>Załóż konto</Link>
            </p>
        </section>
    );
}
