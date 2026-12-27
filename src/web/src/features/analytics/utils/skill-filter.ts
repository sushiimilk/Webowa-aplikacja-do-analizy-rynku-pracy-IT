export const allSkillsTop = 200;

export function parseSkill(value: string | null): string {
    return value?.trim().toLowerCase() ?? '';
}
