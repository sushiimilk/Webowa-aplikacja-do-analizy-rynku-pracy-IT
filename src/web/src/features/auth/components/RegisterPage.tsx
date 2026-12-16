import { useState, type FormEvent } from 'react';
import { Link, Navigate, useSearchParams } from 'react-router';
import { useAuth } from '../hooks/use-auth';
import { errorMessages } from '../utils/error-messages';
import { parseReturnPath, returnParam, withReturnPath } from '../utils/return-path';
import { FormErrors } from './FormErrors';
import './auth.css';

const MIN_PASSWORD_LENGTH = 8;

export function RegisterPage() {
    const { user, register } = useAuth();
    const [searchParams] = useSearchParams();
    const returnPath = parseReturnPath(searchParams.get(returnParam));

    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');
    const [confirmPassword, setConfirmPassword] = useState('');
    const [errors, setErrors] = useState<string[]>([]);
    const [isSubmitting, setIsSubmitting] = useState(false);

    if (user) return <Navigate to={returnPath} replace />;

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (password !== confirmPassword) {
            setErrors(['Hasła nie są takie same.']);
            return;
        }

        setErrors([]);
        setIsSubmitting(true);
        try {
            await register({ email: email.trim(), password });
        } catch (error) {
            setErrors(errorMessages(error, 'Nie udało się założyć konta. Spróbuj ponownie.'));
        } finally {
            setIsSubmitting(false);
        }
    }

    return (
        <section className="auth-page">
            <h1>Załóż konto</h1>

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
                        autoComplete="new-password"
                        required
                        minLength={MIN_PASSWORD_LENGTH}
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                    />
                    <small>Co najmniej {MIN_PASSWORD_LENGTH} znaków, w tym cyfra, mała i wielka litera.</small>
                </label>

                <label className="auth-form__field">
                    <span>Powtórz hasło</span>
                    <input
                        type="password"
                        autoComplete="new-password"
                        required
                        value={confirmPassword}
                        onChange={(e) => setConfirmPassword(e.target.value)}
                    />
                </label>

                <FormErrors messages={errors} />

                <button type="submit" className="button button--primary" disabled={isSubmitting}>
                    {isSubmitting ? 'Zakładanie konta...' : 'Załóż konto'}
                </button>
            </form>

            <p className="auth-page__switch">
                Masz już konto? <Link to={withReturnPath('/logowanie', returnPath)}>Zaloguj się</Link>
            </p>
        </section>
    );
}
