const offerSourceLabels: Record<string, string> = {
    remoteok: 'Remote OK',
    solidjobs: 'SOLID.Jobs',
    nofluffjobs: 'No Fluff Jobs',
};

export function offerSourceLabel(source: string): string {
    return offerSourceLabels[source] ?? source;
}
