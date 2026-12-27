import { capitalize, formatNumber } from '@/lib/format';
import { useAsync } from '@/lib/use-async';
import { getSkillDemand } from '../api/get-skill-demand';
import { allSkillsTop } from '../utils/skill-filter';

type SkillFilterSelectProps = {
    value: string;
    onChange: (skill: string) => void;
};

export function SkillFilterSelect({ value, onChange }: SkillFilterSelectProps) {
    const skills = useAsync(() => getSkillDemand(allSkillsTop), []);
    const options = skills.status === 'success' ? [...skills.data].sort((a, b) => a.skill.localeCompare(b.skill, 'pl')) : [];
    const isListed = value === '' || options.some((option) => option.skill === value);

    return (
        <div className="skill-filter">
            <label className="skill-filter__field">
                <span>Technologia</span>
                <select value={value} onChange={(e) => onChange(e.target.value)}>
                    <option value="">Wszystkie</option>
                    {!isListed && <option value={value}>{capitalize(value)}</option>}
                    {options.map((option) => (
                        <option key={option.skill} value={option.skill}>
                            {capitalize(option.skill)} ({formatNumber(option.offerCount)})
                        </option>
                    ))}
                </select>
            </label>
            {value !== '' && (
                <button type="button" className="button" onClick={() => onChange('')}>
                    Wyczyść
                </button>
            )}
            {skills.status === 'error' && <span className="skill-filter__error">Nie udało się pobrać listy technologii.</span>}
        </div>
    );
}
