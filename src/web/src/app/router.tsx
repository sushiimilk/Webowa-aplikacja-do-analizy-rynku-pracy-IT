import { createBrowserRouter } from 'react-router';
import { AnalyticsPage } from '@/features/analytics/components/AnalyticsPage';
import { LoginPage } from '@/features/auth/components/LoginPage';
import { RegisterPage } from '@/features/auth/components/RegisterPage';
import { CvPage } from '@/features/cv/components/CvPage';
import { FavoritesPage } from '@/features/offers/components/FavoritesPage';
import { OffersPage } from '@/features/offers/components/OffersPage';
import { Layout } from './Layout';
import { NotFoundPage } from './NotFoundPage';

export const router = createBrowserRouter([
    {
        element: <Layout />,
        children: [
            { path: '/', element: <OffersPage /> },
            { path: '/statystyki', element: <AnalyticsPage /> },
            { path: '/cv', element: <CvPage /> },
            { path: '/ulubione', element: <FavoritesPage /> },
            { path: '/logowanie', element: <LoginPage /> },
            { path: '/rejestracja', element: <RegisterPage /> },
            { path: '*', element: <NotFoundPage /> },
        ],
    },
]);
