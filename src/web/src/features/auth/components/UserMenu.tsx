import { NavLink, useLocation } from 'react-router';
import { useAuth } from '../hooks/use-auth';
import { withReturnPath } from '../utils/return-path';
import './auth.css';

const authPages = ['/logowanie', '/rejestracja'];

export function UserMenu() {
    const { user, status, logout } = useAuth();
    const location = useLocation();

    if (status === 'loading') return <div className="user-menu" />;

    if (user) {
        return (
            <div className="user-menu">
                <span className="user-menu__email">{user.email}</span>
                <button type="button" className="button" onClick={() => void logout()}>
                    Wyloguj
                </button>
            </div>
        );
    }

    const returnPath = authPages.includes(location.pathname) ? '/' : `${location.pathname}${location.search}`;

    return (
        <div className="user-menu">
            <NavLink to={withReturnPath('/logowanie', returnPath)}>Zaloguj</NavLink>
            <NavLink to={withReturnPath('/rejestracja', returnPath)} className="button button--primary">
                Załóż konto
            </NavLink>
        </div>
    );
}
