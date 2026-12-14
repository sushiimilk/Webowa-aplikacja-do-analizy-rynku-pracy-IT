import { skillTopOptions } from '../utils/skill-top';

type SkillTopSelectProps = {
    value: number;
    onChange: (top: number) => void;
};

export function SkillTopSelect({ value, onChange }: SkillTopSelectProps) {
    return (
        <label className="skill-top-select">
            <span>Pokaż</span>
            <select value={value} onChange={(e) => onChange(Number(e.target.value))}>
                {skillTopOptions.map((option) => (
                    <option key={option} value={option}>
                        Top {option}
                    </option>
                ))}
            </select>
        </label>
    );
}
