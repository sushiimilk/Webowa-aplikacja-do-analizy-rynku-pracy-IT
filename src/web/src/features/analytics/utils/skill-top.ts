export const skillTopOptions = [10, 15, 30, 50] as const;

export const defaultSkillTop = 15;

export function parseSkillTop(value: string | null): number {
    return skillTopOptions.find((option) => String(option) === value) ?? defaultSkillTop;
}
