import { NavLink, Outlet } from 'react-router';
import { UserMenu } from '@/features/auth/components/UserMenu';
import { useAuth } from '@/features/auth/hooks/use-auth';
import { BackendStatus } from '@/features/system-status/components/BackendStatus';

const links = [
    { to: '/', label: 'Oferty' },
    { to: '/statystyki', label: 'Statystyki' },
    { to: '/cv', label: 'Dopasuj CV' },
];

const userLinks = [{ to: '/ulubione', label: 'Ulubione' }];

export function Layout() {
    const { user } = useAuth();
    const visibleLinks = user ? [...links, ...userLinks] : links;

    return (
        <div className="layout">
            <header className="navbar">
                <span className="brand">RynekIT</span>
                <nav>
                    {visibleLinks.map((link) => (
                        <NavLink key={link.to} to={link.to} end>
                            {link.label}
                        </NavLink>
                    ))}
                </nav>
                <UserMenu />
            </header>

            <main className="container">
                <Outlet />
            </main>

            <footer className="footer">
                <BackendStatus />
            </footer>
        </div>
    );
}
