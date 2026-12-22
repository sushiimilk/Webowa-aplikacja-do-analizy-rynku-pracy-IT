import { useSearchParams } from 'react-router';
import { StatusMessage } from '@/components/ui/StatusMessage';
import { useAsync } from '@/lib/use-async';
import { getMarketSummary } from '../api/get-market-summary';
import { getSalaryStatsByContract } from '../api/get-salary-stats-by-contract';
import { getSkillDemand } from '../api/get-skill-demand';
import { defaultSkillTop, parseSkillTop } from '../utils/skill-top';
import { ContractSalaryChart } from './ContractSalaryChart';
import { SkillDemandChart } from './SkillDemandChart';
import { SkillTopSelect } from './SkillTopSelect';
import { SummaryTiles } from './SummaryTiles';
import './analytics.css';

function SummarySection() {
    const summary = useAsync(getMarketSummary, []);

    if (summary.status === 'loading') return <StatusMessage>Ładowanie wskaźników...</StatusMessage>;
    if (summary.status === 'error') return <StatusMessage variant="error">Nie udało się pobrać wskaźników.</StatusMessage>;

    return <SummaryTiles summary={summary.data} />;
}

function ContractSalarySection() {
    const stats = useAsync(getSalaryStatsByContract, []);

    if (stats.status === 'loading') return <StatusMessage>Ładowanie wynagrodzeń...</StatusMessage>;
    if (stats.status === 'error') return <StatusMessage variant="error">Nie udało się pobrać wynagrodzeń.</StatusMessage>;

    return (
        <>
            <ContractSalaryChart stats={stats.data} />
            <p className="salary-note">
                Miesięcznie w PLN, środek widełek z ogłoszenia. Kwoty podajemy tak jak w ogłoszeniach: przy umowie o
                pracę zwykle brutto, przy B2B netto na fakturze, więc nie da się ich porównać jeden do jednego.
            </p>
        </>
    );
}

function SkillsSection({ top }: { top: number }) {
    const skills = useAsync(() => getSkillDemand(top), [top]);

    if (skills.status === 'loading') return <StatusMessage>Ładowanie technologii...</StatusMessage>;
    if (skills.status === 'error') return <StatusMessage variant="error">Nie udało się pobrać technologii.</StatusMessage>;
    if (skills.data.length === 0) return <StatusMessage>Brak danych o technologiach.</StatusMessage>;

    return <SkillDemandChart skills={skills.data} />;
}

export function AnalyticsPage() {
    const [searchParams, setSearchParams] = useSearchParams();
    const top = parseSkillTop(searchParams.get('top'));

    function handleTopChange(next: number) {
        const params = new URLSearchParams();
        if (next !== defaultSkillTop) params.set('top', String(next));
        setSearchParams(params);
    }

    return (
        <section>
            <h1>Statystyki rynku</h1>
            <SummarySection />

            <h2>Wynagrodzenia: umowa o pracę a B2B</h2>
            <ContractSalarySection />

            <div className="section-header">
                <h2>Najpopularniejsze technologie</h2>
                <SkillTopSelect value={top} onChange={handleTopChange} />
            </div>
            <SkillsSection top={top} />
        </section>
    );
}
